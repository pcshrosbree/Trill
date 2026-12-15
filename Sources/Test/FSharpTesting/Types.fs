namespace FSharpTesting

// The F# shapes under test. Distinct record field names keep F# record inference unambiguous.

/// Plain F# record.
type Rec = { RK: int; RV: int }

/// F# record with [<CLIMutable>]: a public parameterless constructor and property setters.
[<CLIMutable>]
type RecM = { MK: int; MV: int }

/// F# struct record.
[<Struct>]
type RecS = { SK: int; SV: int }

/// Union with fields: an abstract base class with one subclass per case.
type Uni =
    | Small of sk: int * sv: int
    | Big of bk: int * bv: int

/// Enum-like union: no case has fields.
type Color =
    | Red
    | Blue

/// Struct union.
[<Struct>]
type SUni =
    | SSmall of ssk: int * ssv: int
    | SBig of sbk: int * sbv: int

/// An F# class with auto-properties (`member val ... with get, set`).
type ClsPlain() =
    member val K = 0 with get, set
    member val V = 0 with get, set
    override x.ToString() = sprintf "ClsPlain(%d, %d)" x.K x.V

/// A C#-shaped F# class: public mutable fields and a parameterless constructor. It runs columnar, and is
/// the payload whose fields hold the F# values the lambdas compare.
[<AllowNullLiteral>]
type Cls =
    val mutable K: int
    val mutable O: int option
    val mutable R: Rec
    val mutable U: Uni
    val mutable T: int * int
    new() = { K = 0; O = None; R = { RK = 0; RV = 0 }; U = Small(0, 0); T = (0, 0) }
    new(k, o, r, u, t) = { K = k; O = o; R = r; U = u; T = t }
    override x.ToString() = sprintf "Cls(%d, %A, %A, %A, %A)" x.K x.O x.R x.U x.T
