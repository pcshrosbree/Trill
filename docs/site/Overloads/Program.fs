// Generates each operator page's Overloads section, generated/overloads/<page>.md, which the page includes between
// its Definition line and its See also line.
//
// For each page it lists the public methods with the page's operator name on four types: Streamable and Properties
// (on a stream, or on a map definition for the methods whose receiver is IMapDefinition), and Window<TKey, TSource> and
// FilteredWindow<TKey, TSource> (inside an aggregate). Methods of other types are not covered: the Detect methods of
// the pattern interfaces (IAbstractPattern, IPattern), for one, are not listed on detect's page. Each overload gets a C# | F#
// tab pair with its signature, then its XML comments; a type parameter, parameter or return value with no description
// gets no row. The C# declarations and the comments come from DocFX's metadata (the YAML that `docfx metadata` writes
// from the built assembly and its XML documentation file). The F# signatures come from the F# Compiler Service,
// reading the same assembly.
//
// Every overload's F# signature is checked against the C# one: parameter names, parameter types and the result type
// (DocFX's uid form against the F# Compiler Service's types), optional parameters, out parameters, and generic
// constraints. The F# text shown must also equal the text derived from the C# metadata alone (expectedFSharp): names,
// types and the result as F# shows them, the ? of an optional parameter, the constraints, and the call form, which
// returns an out parameter instead of passing it. Each section is then read back from the file written: overload
// blocks must open and close in turn, with no block inside another and every code block, a csharp or fsharp one,
// inside one; every overload block must hold one C# body and one F# body; the C# body must be the declaration of
// exactly one method of its group's type, and on Select's and FollowedByImmediate's pages a method that page's filter
// keeps; the group heading above it must be that method's receiver group; and the F# body must be that derived text.
// Every public method of the four types with an operator page's name must be read back exactly once. Any mismatch, an
// overload with no F# signature, or a page with no overload fails the run (exit 1), and with it build.sh.
//
// Usage: dotnet run --project Overloads -- SITE_DIR METADATA_DIR ASSEMBLY OUT_DIR
//   SITE_DIR      docs/site (reads src/operators/*.md)
//   METADATA_DIR  DocFX's metadata output for the assembly (*.yml)
//   ASSEMBLY      the built Microsoft.StreamProcessing.dll
//   OUT_DIR       where to write <page>.md (emptied first)
open System
open System.IO
open System.Text
open System.Text.RegularExpressions
open FSharp.Compiler.CodeAnalysis
open FSharp.Compiler.Symbols
open FSharp.Compiler.Text
open YamlDotNet.RepresentationModel

let problems = ResizeArray<string>()

// ---------------------------------------------------------------------------------------------------------------------
// F# signatures, from the F# Compiler Service.

type FSig =
    { Type: string
      Name: string
      XmlDocSig: string
      /// The display: a comment line with the call form, [<Extension>] for an extension method, the member line, and
      /// the constraints.
      Text: string
      MemberLine: string
      ParamNames: string list
      ParamTypes: string list
      ParamOptional: bool list
      ReturnType: string
      Constraints: string list }

let stripArity (s: string) = let i = s.IndexOf '`' in if i < 0 then s else s.Substring(0, i)

/// DocFX's uid form of a type: Ns.Type{Arg,...}, {T} for a type parameter, T[] for an array.
let rec canon (t: FSharpType) : string =
    let t = if t.IsAbbreviation then t.StripAbbreviations() else t
    if t.IsGenericParameter then "{" + t.GenericParameter.Name + "}"
    elif t.IsTupleType then "TUPLE(" + String.Join(",", t.GenericArguments |> Seq.map canon) + ")"
    elif t.IsFunctionType then "FUNCTION(" + String.Join(",", t.GenericArguments |> Seq.map canon) + ")"
    elif t.HasTypeDefinition then
        let e = t.TypeDefinition
        if e.IsArrayType then canon t.GenericArguments.[0] + "[]"
        elif e.IsByRef || e.LogicalName = "byref`2" || e.LogicalName = "byref" || e.LogicalName = "outref" || e.LogicalName = "inref" then
            canon t.GenericArguments.[0]
        else
            let name =
                match e.TryFullName with
                | Some n -> String.Join(".", n.Replace('+', '.').Split('.') |> Array.map stripArity)
                | None -> "UNKNOWN:" + e.DisplayName
            let gargs = t.GenericArguments |> Seq.map canon |> List.ofSeq
            if gargs.IsEmpty then name else name + "{" + String.Join(",", gargs) + "}"
    else "UNKNOWN"

let fsharpSignatures (assembly: string) (typeNames: string list) : Map<string, FSig> =
    let checker = FSharpChecker.Create()
    let dir = Directory.CreateTempSubdirectory("trill-overloads-")
    try
        let scriptPath = Path.Combine(dir.FullName, "probe.fsx")
        // A verbatim string escapes a quote by doubling it.
        let source = sprintf "#r @\"%s\"\nopen Microsoft.StreamProcessing\nlet x = 1\n" ((Path.GetFullPath assembly).Replace("\"", "\"\""))
        File.WriteAllText(scriptPath, source)
        let opts, diags =
            checker.GetProjectOptionsFromScript(scriptPath, SourceText.ofString source, assumeDotNetFramework = false, useSdkRefs = true)
            |> Async.RunSynchronously
        for d in diags do problems.Add(sprintf "F# Compiler Service, options: %A" d)
        let results = checker.ParseAndCheckProject(opts) |> Async.RunSynchronously
        for d in results.Diagnostics do problems.Add(sprintf "F# Compiler Service: %s" (d.ToString()))
        let asm = results.ProjectContext.GetReferencedAssemblies() |> List.find (fun a -> a.SimpleName = "Microsoft.StreamProcessing")
        let ctx = FSharpDisplayContext.Empty.WithShortTypeNames(true)
        let fmt (t: FSharpType) = t.Format(ctx)
        let isOptional (p: FSharpParameter) =
            p.IsOptionalArg || p.Attributes |> Seq.exists (fun a -> a.AttributeType.CompiledName = "OptionalAttribute")
        [ for typeName in typeNames do
            match asm.Contents.FindEntityByPath(typeName.Split('.') |> List.ofArray) with
            | None -> problems.Add(sprintf "F# Compiler Service: type %s not found" typeName)
            | Some ent ->
                let tyParams = ent.GenericParameters |> Seq.map (fun g -> "'" + g.Name) |> List.ofSeq
                let selfType = if tyParams.IsEmpty then ent.DisplayName else sprintf "%s<%s>" ent.DisplayName (String.Join(",", tyParams))
                for m in ent.MembersFunctionsAndValues do
                    if m.Accessibility.IsPublic && not m.IsPropertyGetterMethod && not m.IsPropertySetterMethod
                       && not m.IsConstructor && not m.IsEvent && not (m.CompiledName.StartsWith "op_") && m.IsMember then
                        let name = m.CompiledName
                        let ps = m.CurriedParameterGroups |> Seq.concat |> List.ofSeq
                        let pname (p: FSharpParameter) = defaultArg p.Name "_"
                        let param (p: FSharpParameter) = sprintf "%s%s: %s" (if isOptional p then "?" else "") (pname p) (fmt p.Type)
                        let ret = fmt m.ReturnParameter.Type
                        let isExt = m.IsExtensionMember || (m.Attributes |> Seq.exists (fun a -> a.AttributeType.CompiledName = "ExtensionAttribute"))
                        let argText = if ps.IsEmpty then "unit" else String.Join(" * ", ps |> List.map param)
                        // The method's own generic constraints: comparable with the C# ones, and as F# writes them.
                        let constraints =
                            [ for g in m.GenericParameters do
                                let isStruct = g.Constraints |> Seq.exists (fun c -> c.IsNonNullableValueTypeConstraint)
                                for c in g.Constraints do
                                    if c.IsNonNullableValueTypeConstraint then yield g.Name, "struct", sprintf "'%s: struct" g.Name
                                    elif c.IsReferenceTypeConstraint then yield g.Name, "class", sprintf "'%s: not struct" g.Name
                                    elif c.IsRequiresDefaultConstructorConstraint then
                                        if not isStruct then yield g.Name, "new", sprintf "'%s: (new: unit -> '%s)" g.Name g.Name
                                    elif c.IsCoercesToConstraint then
                                        let target = canon c.CoercesToTarget
                                        if not (isStruct && target = "System.ValueType") then
                                            let shown = fmt c.CoercesToTarget
                                            yield g.Name, "base=" + shown.Replace("'", "").Replace(" ", ""), sprintf "'%s :> %s" g.Name shown
                                    else yield g.Name, "OTHER", sprintf "'%s: (unsupported constraint)" g.Name ]
                        let whenText = if constraints.IsEmpty then "" else "\n    when " + String.Join(" and ", constraints |> List.map (fun (_, _, t) -> t))
                        let memberLine =
                            if isExt && not ps.IsEmpty then sprintf "static member %s: %s -> %s" name argText ret
                            elif m.IsInstanceMember then sprintf "member %s: %s -> %s" name argText ret
                            else sprintf "static member %s: %s -> %s" name argText ret
                        // How F# code calls it. F# returns a trailing out parameter after the result, in a tuple.
                        let outs = ps |> List.filter (fun p -> p.IsOutArg)
                        let ins = ps |> List.filter (fun p -> not p.IsOutArg)
                        let trailingOuts = outs.IsEmpty || (ps |> List.skip ins.Length |> List.forall (fun p -> p.IsOutArg))
                        let callText recv (args: FSharpParameter list) =
                            let call = sprintf "%s.%s(%s)" recv name (String.Join(", ", args |> List.map pname))
                            if outs.IsEmpty then call
                            elif trailingOuts then sprintf "let result, %s = %s" (String.Join(", ", outs |> List.map pname)) call
                            else call + " (UNSUPPORTED: an out parameter before an in parameter)"
                        let text =
                            if isExt && not ps.IsEmpty then
                                let args = ps.Tail |> List.filter (fun p -> not (p.IsOutArg && trailingOuts))
                                sprintf "// type %s; F# calls it as %s\n[<Extension>]\n%s%s" selfType (callText (pname ps.Head) args) memberLine whenText
                            else
                                let args = ps |> List.filter (fun p -> not (p.IsOutArg && trailingOuts))
                                let call = if outs.IsEmpty then "" else "; F# calls it as " + callText "x" args
                                sprintf "// type %s%s\n%s%s" selfType call memberLine whenText
                        yield m.XmlDocSig,
                              { Type = typeName; Name = name; XmlDocSig = m.XmlDocSig; Text = text; MemberLine = memberLine
                                ParamNames = ps |> List.map pname; ParamTypes = ps |> List.map (fun p -> canon p.Type)
                                ParamOptional = ps |> List.map isOptional; ReturnType = canon m.ReturnParameter.Type
                                Constraints = constraints |> List.map (fun (g, k, _) -> g + ":" + k) } ]
        |> Map.ofList
    finally
        dir.Delete(true)

// ---------------------------------------------------------------------------------------------------------------------
// DocFX's metadata (ManagedReference YAML).

type Param = { Id: string; PType: string; Description: string }

type Item =
    { Uid: string; CommentId: string; Name: string; Kind: string; Overload: string; IsExtension: bool
      Summary: string; Remarks: string; Content: string; Parameters: Param list; TypeParameters: Param list
      Return: Param option }

let child (n: YamlNode) (key: string) =
    match n with
    | :? YamlMappingNode as m ->
        m.Children |> Seq.tryFind (fun kv -> (kv.Key :?> YamlScalarNode).Value = key) |> Option.map (fun kv -> kv.Value)
    | _ -> None

let scalar n key = match child n key with Some (:? YamlScalarNode as s) -> s.Value | _ -> null

let sequence n key =
    match child n key with
    | Some (:? YamlSequenceNode as s) -> List.ofSeq s.Children
    | _ -> []

let loadItems (file: string) =
    use reader = new StreamReader(file)
    let stream = YamlStream()
    stream.Load(reader)
    let root = stream.Documents.[0].RootNode
    let param p = { Id = scalar p "id"; PType = scalar p "type"; Description = scalar p "description" }
    [ for i in sequence root "items" ->
        let syn = child i "syntax"
        let synScalar k = match syn with Some s -> scalar s k | None -> null
        let synSeq k = match syn with Some s -> sequence s k | None -> []
        { Uid = scalar i "uid"; CommentId = scalar i "commentId"; Name = scalar i "name"; Kind = scalar i "type"
          Overload = scalar i "overload"; IsExtension = scalar i "isExtensionMethod" = "true"
          Summary = scalar i "summary"; Remarks = scalar i "remarks"; Content = synScalar "content"
          Parameters = synSeq "parameters" |> List.map param; TypeParameters = synSeq "typeParameters" |> List.map param
          Return = (match syn |> Option.bind (fun s -> child s "return") with Some r -> Some (param r) | None -> None) } ]

// ---------------------------------------------------------------------------------------------------------------------
// Text helpers.

/// Splits on sep outside <>, (), {} and [].
let splitTop (sep: char) (s: string) =
    let out = ResizeArray<string>()
    let cur = StringBuilder()
    let mutable depth = 0
    for ch in s do
        if "<({[".IndexOf ch >= 0 then depth <- depth + 1
        elif ">)}]".IndexOf ch >= 0 then depth <- depth - 1
        if ch = sep && depth = 0 then
            out.Add(cur.ToString().Trim())
            cur.Clear() |> ignore
        else cur.Append ch |> ignore
    if cur.ToString().Trim() <> "" then out.Add(cur.ToString().Trim())
    List.ofSeq out

let modifiers = set [ "public"; "static"; "virtual"; "abstract"; "override"; "sealed"; "new"; "extern"; "unsafe" ]

/// A C# declaration, 'public static R Name<...>(params) where ...', as its result type text and parameter texts.
let parseContent (content: string) (mname: string) =
    let words = content.Split(' ') |> List.ofArray |> List.skipWhile modifiers.Contains
    let rest = String.Join(" ", words)
    let m = Regex.Match(rest, " " + Regex.Escape mname + "(?=[<(])")
    let ret = rest.Substring(0, m.Index)
    let i = rest.IndexOf('(', m.Index + m.Length)
    let mutable depth = 0
    let mutable j = i
    let mutable fin = false
    while not fin && j < rest.Length do
        if rest.[j] = '(' then depth <- depth + 1
        elif rest.[j] = ')' then depth <- depth - 1
        if depth = 0 then fin <- true else j <- j + 1
    ret, splitTop ',' (rest.Substring(i + 1, j - i - 1))

/// A base-type constraint's type, compared without the F# type-parameter quote and spaces: IComparable<'T> and
/// IComparable<T> are the same.
let normBase (s: string) = s.Replace("'", "").Replace(" ", "")

/// C# 'where T : a, b' clauses, in order, as (type parameter, constraint) with the constraint "new", "struct",
/// "class" or "base=<type>".
let csConstraintList (content: string) =
    [ for clause in content.Split(" where ") |> Array.skip 1 do
        let k = clause.IndexOf(" : ")
        let t, cs = clause.Substring(0, k), clause.Substring(k + 3)
        for c in splitTop ',' cs do
            match c with
            | "new()" -> yield t, "new"
            | "struct" -> yield t, "struct"
            | "class" -> yield t, "class"
            | other when Regex.IsMatch(other, @"^[A-Za-z_][\w.]*(<.*>)?$") && other <> "unmanaged" && other <> "notnull" ->
                yield t, "base=" + normBase other
            | other -> yield t, sprintf "UNSUPPORTED(%s)" other ]

/// The C# constraints, sorted, as "T:new", "T:struct", "T:class", "T:base=<type>".
let csConstraints (content: string) =
    csConstraintList content |> List.map (fun (t, k) -> t + ":" + k) |> List.sortWith (fun a b -> String.CompareOrdinal(a, b))

/// The parameter segments of the F# member line: split on top-level " * " before the last top-level " -> ".
let fsParamSegments (f: FSig) =
    let body = f.MemberLine.Substring(f.MemberLine.IndexOf(": ") + 2)
    let mutable depth = 0
    let mutable cut = body.Length
    for i in 0 .. body.Length - 1 do
        let ch = body.[i]
        if ch = '<' then depth <- depth + 1
        elif ch = '>' && i > 0 && body.[i - 1] <> '-' then depth <- depth - 1
        elif String.CompareOrdinal(body, i, " -> ", 0, 4) = 0 && depth = 0 then cut <- i
    let args = body.Substring(0, cut)
    let segs = ResizeArray<string>()
    let cur = StringBuilder()
    depth <- 0
    let mutable i = 0
    while i < args.Length do
        let ch = args.[i]
        if ch = '<' then depth <- depth + 1
        elif ch = '>' then depth <- depth - 1
        if depth = 0 && String.CompareOrdinal(args, i, " * ", 0, 3) = 0 then
            segs.Add(cur.ToString())
            cur.Clear() |> ignore
            i <- i + 3
        else
            cur.Append ch |> ignore
            i <- i + 1
    segs.Add(cur.ToString())
    if f.ParamNames.IsEmpty then [] else List.ofSeq segs

/// Whitespace collapsed to single spaces; "" for none.
let text (s: string) = if String.IsNullOrEmpty s then "" else String.Join(" ", s.Split((null: char[]), StringSplitOptions.RemoveEmptyEntries))

let escape (s: string) =
    s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;").Replace("'", "&#x27;")

let methodName (name: string) = name.Split('(').[0].Split('<').[0]

// ---------------------------------------------------------------------------------------------------------------------
// The cross-check and the rendering.

/// F#'s names for the .NET types it has keywords for.
let fsKeywords =
    dict [ "System.SByte", "sbyte"; "System.Byte", "byte"; "System.Int16", "int16"; "System.UInt16", "uint16"
           "System.Int32", "int"; "System.UInt32", "uint32"; "System.Int64", "int64"; "System.UInt64", "uint64"
           "System.Single", "float32"; "System.Double", "float"; "System.Decimal", "decimal"; "System.Boolean", "bool"
           "System.String", "string"; "System.Object", "obj"; "System.Char", "char"; "System.Void", "unit" ]

/// How F# shows a type, derived from DocFX's uid form of it (not from the F# Compiler Service): short names, 'T for
/// a type parameter, F#'s keywords, Name<A,B> for a generic type, and F#'s postfix forms "T array" for an array and
/// "T seq" for IEnumerable<T>.
let rec fsDisplay (uid: string) : string =
    if uid.EndsWith "[]" then fsDisplay (uid.Substring(0, uid.Length - 2)) + " array"
    elif uid.StartsWith "{" && uid.EndsWith "}" && uid.IndexOf('{', 1) < 0 then "'" + uid.Substring(1, uid.Length - 2)
    else
        let i = uid.IndexOf '{'
        let short (n: string) = match fsKeywords.TryGetValue n with | true, k -> k | _ -> n.Substring(n.LastIndexOf '.' + 1)
        if i < 0 then short uid
        else
            let args = splitTop ',' (uid.Substring(i + 1, uid.Length - i - 2)) |> List.map fsDisplay
            match uid.Substring(0, i), args with
            | "System.Collections.Generic.IEnumerable", [ a ] -> a + " seq"
            | name, _ -> short name + "<" + String.Join(",", args) + ">"

/// The F# text the page must show for an overload, derived from DocFX's C# metadata alone: the comment line with the
/// call form (an out parameter returned, not passed), [<Extension>] for an extension method, the member line with
/// each parameter's name, ? for an optional one and byref<> for an out one, the result type, and the constraints.
let expectedFSharp (key: string) (item: Item) =
    let mname = methodName item.Name
    let _, ptexts = parseContent item.Content mname
    let isStatic = item.Content.Split(' ') |> Seq.takeWhile modifiers.Contains |> Seq.contains "static"
    let ps =
        List.zip item.Parameters ptexts
        |> List.map (fun (p, t) -> p, t.StartsWith "out ", (splitTop '=' t).Length > 1)
    let param (p: Param, out, opt) =
        (if opt then "?" else "") + p.Id + ": " + (if out then "byref<" + fsDisplay p.PType + ">" else fsDisplay p.PType)
    let args = if ps.IsEmpty then "unit" else String.Join(" * ", ps |> List.map param)
    let ret = match item.Return with Some r -> fsDisplay r.PType | None -> "unit"
    let memberLine = (if isStatic then "static member " else "member ") + mname + ": " + args + " -> " + ret
    let tparams = item.TypeParameters |> List.map (fun t -> t.Id)
    let quote (s: string) = tparams |> List.fold (fun (acc: string) t -> Regex.Replace(acc, @"\b" + Regex.Escape t + @"\b", "'" + t)) s
    let constraints =
        csConstraintList item.Content
        |> List.map (fun (t, k) ->
            match k with
            | "new" -> sprintf "'%s: (new: unit -> '%s)" t t
            | "struct" -> sprintf "'%s: struct" t
            | "class" -> sprintf "'%s: not struct" t
            | _ -> sprintf "'%s :> %s" t (quote (k.Substring 5)))
    let whenText = if constraints.IsEmpty then "" else "\n    when " + String.Join(" and ", constraints)
    let selfType =
        match key with
        | "Window" -> "Window<'TKey,'TSource>"
        | "FilteredWindow" -> "FilteredWindow<'TKey,'TSource>"
        | k -> k
    let outs = ps |> List.filter (fun (_, out, _) -> out) |> List.map (fun (p, _, _) -> p.Id)
    let call recv (args: (Param * bool * bool) list) =
        let c = sprintf "%s.%s(%s)" recv mname (String.Join(", ", args |> List.filter (fun (_, out, _) -> not out) |> List.map (fun (p, _, _) -> p.Id)))
        if outs.IsEmpty then c else sprintf "let result, %s = %s" (String.Join(", ", outs)) c
    if item.IsExtension then
        let (recv: Param), _, _ = ps.Head
        sprintf "// type %s; F# calls it as %s\n[<Extension>]\n%s%s" selfType (call recv.Id ps.Tail) memberLine whenText
    else
        sprintf "// type %s%s\n%s%s" selfType (if outs.IsEmpty then "" else "; F# calls it as " + call "x" ps) memberLine whenText

let crossCheck (key: string) (item: Item) (f: FSig) =
    // The text the page shows must be the text the C# metadata implies.
    let expected = expectedFSharp key item
    if f.Text <> expected then
        problems.Add(sprintf "F# display mismatch %s:\n     expected %s\n     shown    %s" item.CommentId (expected.Replace("\n", " / ")) (f.Text.Replace("\n", " / ")))
    let _, ptexts = parseContent item.Content (methodName item.Name)
    let csOut = ptexts |> List.map (fun t -> t.StartsWith "out ")
    let want =
        item.Parameters |> List.map (fun p -> p.Id), item.Parameters |> List.map (fun p -> p.PType),
        (match item.Return with Some r -> r.PType | None -> "System.Void"),
        ptexts |> List.map (fun t -> (splitTop '=' t).Length > 1), csOut, csConstraints item.Content
    let got =
        f.ParamNames, f.ParamTypes, (if f.ReturnType = "Microsoft.FSharp.Core.Unit" then "System.Void" else f.ReturnType),
        f.ParamOptional, fsParamSegments f |> List.map (fun s -> s.Contains "byref<" || s.Contains "outref<"),
        f.Constraints |> List.sortWith (fun a b -> String.CompareOrdinal(a, b))
    // An out parameter must be shown as a value the F# call returns, never as an argument.
    if List.contains true csOut && not (f.Text.Contains "F# calls it as let result, ") then
        problems.Add(sprintf "%s: an out parameter, but the F# call form does not return it" item.CommentId)
    if got <> want then problems.Add(sprintf "C#/F# mismatch %s:\n     C# %A\n     F# %A" item.CommentId want got)

let anchor (item: Item) (used: Collections.Generic.HashSet<string>) =
    let m = Regex.Match(item.Uid, @"\((.*)\)")
    let sig0 = if m.Success then m.Groups.[1].Value else ""
    let sig1 =
        Regex.Replace(sig0.Replace("System.Linq.Expressions.Expression", "").Replace("Microsoft.StreamProcessing.", "").Replace("System.", ""),
                      "[^A-Za-z0-9]+", "-").Trim('-').ToLowerInvariant()
    let full = "ovl-" + (methodName item.Name).ToLowerInvariant() + "-" + sig1
    let a = (if full.Length > 90 then full.Substring(0, 90) else full).TrimEnd('-')
    let mutable result = a
    let mutable n = 2
    while used.Contains result do
        result <- sprintf "%s-%d" a n
        n <- n + 1
    used.Add result |> ignore
    result

let render (fsigs: Map<string, FSig>) (key: string) (item: Item) isOpen used =
    let mname = methodName item.Name
    let ftext =
        match fsigs.TryFind item.CommentId with
        | None ->
            problems.Add(sprintf "no F# signature for %s" item.CommentId)
            "// (no F# signature generated)"
        | Some f ->
            crossCheck key item f
            f.Text
    // The summary line: the call by its parameter types (an extension method's own source parameter left out), and
    // its result type, from DocFX's display name and the C# declaration.
    let retCs, _ = parseContent item.Content mname
    let open' = item.Name.IndexOf '('
    let ptypes = splitTop ',' (item.Name.Substring(open' + 1, item.Name.Length - open' - 2))
    let ptypes = if item.IsExtension then List.tail ptypes else ptypes
    let short = escape (sprintf "%s(%s) → %s" mname (String.Join(", ", ptypes)) retCs)
    [ yield sprintf "<details class=\"trill-overload\" id=\"%s\"%s>" (anchor item used) (if isOpen then " open" else "")
      yield sprintf "<summary><code>%s</code></summary>" short
      yield ""
      for tab, label, body in [ "csharp", "C#", item.Content; "fsharp", "F#", ftext ] do
          yield! [ sprintf "# [%s](#tab/%s)" label tab; ""; "```" + tab; body; "```"; "" ]
      yield! [ "---"; "" ]
      for part in [ item.Summary; item.Remarks ] do
          if text part <> "" then yield! [ sprintf "<div class=\"trill-overload-text\">%s</div>" (text part); "" ]
      let dl =
          [ for t in item.TypeParameters do
              if text t.Description <> "" then yield sprintf "<dt>Type parameter <code>%s</code></dt><dd>%s</dd>" t.Id (text t.Description)
            for p in item.Parameters do
              if text p.Description <> "" then yield sprintf "<dt>Parameter <code>%s</code></dt><dd>%s</dd>" p.Id (text p.Description)
            match item.Return with
            | Some r when text r.Description <> "" -> yield sprintf "<dt>Returns</dt><dd>%s</dd>" (text r.Description)
            | _ -> () ]
      if not dl.IsEmpty then yield! [ "<dl class=\"trill-overload-doc\">" + String.Join("", dl) + "</dl>"; "" ]
      yield! [ "</details>"; "" ] ]

// ---------------------------------------------------------------------------------------------------------------------

// The four types, each with its group heading: {0} names the receiver, {1} the operator.
let types =
    [ "Streamable", "Microsoft.StreamProcessing.Streamable", "{0}: <code>Streamable.{1}</code>"
      "Properties", "Microsoft.StreamProcessing.Properties", "{0}: <code>Properties.{1}</code>"
      "Window", "Microsoft.StreamProcessing.Window`2", "Inside an aggregate: <code>Window&lt;TKey, TSource&gt;.{1}</code>"
      "FilteredWindow", "Microsoft.StreamProcessing.FilteredWindow`2",
      "Inside an aggregate, after <code>Where</code>: <code>FilteredWindow&lt;TKey, TSource&gt;.{1}</code>" ]

// The receivers an extension method on Streamable or Properties may have: (its type in DocFX's uid form, the suffix of
// the group heading's id, and the words the heading names it by).
let receivers =
    [ "Microsoft.StreamProcessing.IStreamable{", "", "On a stream"
      "Microsoft.StreamProcessing.IMapDefinition{", "-map-definition", "On a map definition (<code>IMapDefinition</code>)" ]

/// The group an overload's heading puts it in: (heading id suffix, receiver words); None for an unknown receiver.
let receiverOf (key: string) (i: Item) =
    if key = "Window" || key = "FilteredWindow" then Some ("", "")
    else
        receivers |> List.tryPick (fun (prefix, suffix, words) ->
            if i.IsExtension && not i.Parameters.IsEmpty && i.Parameters.Head.PType.StartsWith prefix then Some (suffix, words) else None)

type Block = { Group: string; Id: string; CSharp: ResizeArray<string>; FSharp: ResizeArray<string> }

/// Reads a written section back: each overload block, the whole id of the group heading it sits under (such as
/// streamable-map-definition), and the bodies of the csharp and fsharp code fences inside it. The overload open at
/// each line is tracked: an overload opened inside another, a closing tag with no overload open, a code block outside
/// an open overload, a code block opened by anything but ```csharp or ```fsharp, and an overload or code block still
/// open at the end each fail the run.
let readBack (page: string) (md: string) =
    let blocks = ResizeArray<Block>()
    let mutable group = ""
    let mutable current : Block option = None
    // (the opening run of backticks or tildes, the language, the overload, the body)
    let mutable fence : (string * string * Block option * ResizeArray<string>) option = None
    // Markdown's fences, as DocFX reads them: up to three spaces, then three or more backticks or tildes; a fence
    // closes on a run of its own character at least as long, with nothing after it.
    let opener = Regex(@"^ {0,3}(`{3,}|~{3,})(.*)$")
    let closer = Regex(@"^ {0,3}(`{3,}|~{3,})[ \t]*$")
    let closes (run: string) line =
        let c = closer.Match line
        c.Success && c.Groups.[1].Value.[0] = run.[0] && c.Groups.[1].Value.Length >= run.Length
    for line in md.Split('\n') do
        match fence with
        | Some (run, lang, owner, body) when closes run line ->
            match owner, lang with
            | Some b, "csharp" -> b.CSharp.Add(String.Join("\n", body))
            | Some b, "fsharp" -> b.FSharp.Add(String.Join("\n", body))
            | _ -> ()
            fence <- None
        | Some (_, _, _, body) -> body.Add line
        | None ->
            let h = Regex.Match(line, "<h3 id=\"overloads-([a-z-]+)\"")
            if h.Success then group <- h.Groups.[1].Value
            let d = Regex.Match(line, "<details class=\"trill-overload\" id=\"([^\"]+)\"")
            if d.Success then
                match current with
                | Some outer -> problems.Add(sprintf "read back %s.md: overload %s opens inside overload %s" page d.Groups.[1].Value outer.Id)
                | None -> ()
                let b = { Group = group; Id = d.Groups.[1].Value; CSharp = ResizeArray(); FSharp = ResizeArray() }
                blocks.Add b
                current <- Some b
            if line.Contains "</details>" then
                match current with
                | Some _ -> current <- None
                | None -> problems.Add(sprintf "read back %s.md: a closing </details> with no overload open" page)
            let f = opener.Match line
            if f.Success then
                let lang = if line = "```csharp" || line = "```fsharp" then line.Substring 3 else ""
                if lang = "" then problems.Add(sprintf "read back %s.md: a code block opened by %s, not ```csharp or ```fsharp" page (line.Trim()))
                if current.IsNone then
                    problems.Add(sprintf "read back %s.md: %s code block outside an open overload" page (if lang = "" then "an unsupported" else "a " + lang))
                fence <- Some (f.Groups.[1].Value, lang, current, ResizeArray())
    match current with
    | Some b -> problems.Add(sprintf "read back %s.md: overload %s is still open at the end of the section" page b.Id)
    | None -> ()
    if fence.IsSome then problems.Add(sprintf "read back %s.md: a code block is not closed" page)
    blocks

/// Select's overload whose selector also takes the event's start time: Expression<Func<long, TPayload, TResult>>.
let startTimeSelector (i: Item) =
    i.Parameters.Length > 1 && i.Parameters.[1].PType.StartsWith "System.Linq.Expressions.Expression{System.Func{System.Int64,"

let twoStreams (i: Item) =
    i.Parameters.Length > 1 && i.Parameters.[1].PType.StartsWith "Microsoft.StreamProcessing.IStreamable{"

[<EntryPoint>]
let main argv =
    if argv.Length <> 4 then
        eprintfn "usage: Overloads SITE_DIR METADATA_DIR ASSEMBLY OUT_DIR"
        2
    else
    let site, metadata, assembly, outDir = argv.[0], argv.[1], argv.[2], argv.[3]
    let fsigs = fsharpSignatures assembly (types |> List.map (fun (_, t, _) -> t))
    let items =
        types |> List.map (fun (key, t, _) -> key, loadItems (Path.Combine(metadata, t.Replace('`', '-') + ".yml"))) |> Map.ofList
    // Page -> (operator name, filter): the name is the first word of the page's title; a filter splits a name
    // across two pages.
    let pages =
        Directory.GetFiles(Path.Combine(site, "src", "operators"), "*.md")
        |> Array.sortWith (fun a b -> String.CompareOrdinal(a, b))
        |> Array.map (fun p ->
            let title = File.ReadLines p |> Seq.find (fun l -> l.StartsWith "# ")
            let page = Path.GetFileNameWithoutExtension p
            let name = title.Substring(2).Split(' ').[0]
            page,
            match page with
            | "select" -> name, (fun i -> not (startTimeSelector i))
            | "select-start-time" -> name, startTimeSelector
            | "followed-by-immediate" -> name, (fun i -> not (twoStreams i))
            | "followed-by-immediate-two-streams" -> name, twoStreams
            | _ -> name, (fun _ -> true))
    if Directory.Exists outDir then Directory.Delete(outDir, true)
    Directory.CreateDirectory outDir |> ignore
    let mutable total = 0
    // (operator name, the overload's comment id) for every overload read back from a written section, for the
    // completeness check below.
    let shown = ResizeArray<string * string>()
    for page, (name, keep) in pages do
        let groups =
            [ for key, _, label in types do
                let its = items.[key] |> List.filter (fun i -> i.Kind = "Method" && (i.Overload <> null && i.Overload.EndsWith("." + name + "*")) && keep i)
                for i in its |> List.filter (fun i -> (receiverOf key i).IsNone) do
                    problems.Add(sprintf "%s: %s has a receiver no group heading names" page i.CommentId)
                for (suffix, words), group in its |> List.filter (fun i -> (receiverOf key i).IsSome) |> List.groupBy (fun i -> (receiverOf key i).Value) do
                    yield key, key.ToLowerInvariant() + suffix, String.Format(label, words, name), group ]
        let n = groups |> List.sumBy (fun (_, _, _, its) -> its.Length)
        if n = 0 then problems.Add(sprintf "%s: no public overload named %s" page name)
        else
            total <- total + n
            let used = Collections.Generic.HashSet<string>()
            let lines =
                [ yield "<!-- Generated by docs/site/Overloads from Microsoft.StreamProcessing.dll and its XML documentation file. -->"
                  yield! [ ""; "<h2 id=\"overloads\">Overloads</h2>"; "" ]
                  yield sprintf "This section lists %d public %s from the assembly and its XML documentation. Choosing C# or F# switches every signature on this page. If your browser allows it, the site remembers your choice on other pages."
                            n (if n = 1 then "overload" else "overloads")
                  yield ""
                  for key, group, label, its in groups do
                      yield! [ sprintf "<h3 id=\"overloads-%s\">%s (%d)</h3>" group label its.Length; "" ]
                      for i in its do
                          yield! render fsigs key i (its.Length <= 3) used ]
            let file = Path.Combine(outDir, page + ".md")
            File.WriteAllText(file, String.Join("\n", lines).TrimEnd('\n') + "\n")
            // Read the section back as written: one C# and one F# body per overload block; the C# body is the
            // declaration of exactly one method of the block's type, and the F# body is the text that declaration
            // implies.
            for b in readBack page (File.ReadAllText file) do
                let typeOf (k, _, _) = b.Group = (k: string).ToLowerInvariant() || b.Group.StartsWith(k.ToLowerInvariant() + "-")
                match types |> List.tryFind typeOf, List.ofSeq b.CSharp, List.ofSeq b.FSharp with
                | None, _, _ -> problems.Add(sprintf "read back %s.md: %s sits under no group heading of the four types" page b.Id)
                | Some (key, _, _), [ cs ], [ fs ] ->
                    match items.[key] |> List.filter (fun i -> i.Kind = "Method" && i.Content = cs) with
                    | [ i ] ->
                        let want = expectedFSharp key i
                        if fs <> want then
                            problems.Add(sprintf "read back %s.md: %s: the F# body is not the text its C# declaration implies:\n     expected %s\n     written  %s"
                                             page b.Id (want.Replace("\n", " / ")) (fs.Replace("\n", " / ")))
                        // The heading above the overload must be its receiver's group.
                        match receiverOf key i with
                        | Some (suffix, _) when key.ToLowerInvariant() + suffix <> b.Group ->
                            problems.Add(sprintf "read back %s.md: %s sits under heading overloads-%s, but its receiver's group is overloads-%s%s"
                                             page b.Id b.Group (key.ToLowerInvariant()) suffix)
                        | _ -> ()
                        // On a split operator (Select, FollowedByImmediate), each overload must be on its own page.
                        if not (keep i) then
                            problems.Add(sprintf "read back %s.md: %s is %s, which belongs on the other page of the %s split"
                                             page b.Id i.CommentId name)
                        shown.Add((name, i.CommentId))
                    | found -> problems.Add(sprintf "read back %s.md: %s: its C# body is the declaration of %d methods of %s, not one" page b.Id found.Length key)
                | Some _, cs, fs -> problems.Add(sprintf "read back %s.md: %s has %d C# and %d F# bodies, not one of each" page b.Id cs.Length fs.Length)
    // Completeness, both ways, against the F# Compiler Service's own list of the four types' public methods: every
    // public method with an operator page's name is read back exactly once (a split operator's two pages together),
    // and everything read back is such a method.
    for name in pages |> Array.map (fun (_, (n, _)) -> n) |> Array.distinct do
        let expected = fsigs |> Map.toList |> List.filter (fun (_, f) -> f.Name = name) |> List.map fst |> set
        let got = shown |> Seq.filter (fun (n, _) -> n = name) |> Seq.map snd |> List.ofSeq
        for id in expected - set got do problems.Add(sprintf "completeness: %s: public method %s has no section" name id)
        for id in set got - expected do problems.Add(sprintf "completeness: %s: %s is shown but is not a public method named %s on the four types" name id name)
        for id in got |> List.countBy id |> List.filter (fun (_, c) -> c > 1) |> List.map fst do
            problems.Add(sprintf "completeness: %s: %s is shown more than once" name id)
    if problems.Count > 0 then
        eprintfn "Overloads: %d problem(s):" problems.Count
        for p in problems do eprintfn "  %s" p
        1
    else
        printfn "Overloads: %d pages, %d overloads of Streamable, Properties, Window and FilteredWindow (no other type's methods, such as the pattern interfaces' Detect, are covered); every F# signature matches its C# declaration (parameter names and types, result type, optional and out parameters, generic constraints); each written section, read back, has its overload blocks closed in turn, no code block but one C# and one F# body per block, each block under its receiver's group heading and on its own page of a split operator, and the F# body the text the C# declaration implies; and every public method of the four types with an operator page's name is read back once" pages.Length total
        0
