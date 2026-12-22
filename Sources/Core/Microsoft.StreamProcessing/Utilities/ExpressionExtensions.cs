// *********************************************************************
// Copyright (c) Microsoft Corporation.  All rights reserved.
// Licensed under the MIT License
// *********************************************************************
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics.Contracts;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.StreamProcessing.Internal;
using Microsoft.StreamProcessing.Internal.Collections;

namespace Microsoft.StreamProcessing
{
    internal static class ExpressionExtensions
    {
        // Whether a method is one of the comparisons Trill builds to take their arguments by reference, MemberEquality<T>
        // and PropertyEquality<T>. Generated code passes their in parameters' arguments with no keyword; any other
        // method's by-reference parameter keeps its keyword. ColumnWriteFinder still counts every by-reference argument,
        // these included, as a possible write: a compiled comparison may call a member's code that writes its receiver.
        internal static bool IsComparisonByReference(MethodBase method)
        {
            var t = method.DeclaringType;
            if (t == null || !t.IsGenericType) return false;
            var d = t.GetGenericTypeDefinition();
            return d == typeof(MemberEquality<>) || d == typeof(PropertyEquality<>);
        }

        public static Expression<Comparison<TComparison>> InlineCalls<TComparison>(this Expression<Comparison<TComparison>> function)
        {
            Contract.Requires(function != null);
            return CallInlinerCallRewriter.Inline<Comparison<TComparison>>(function);
        }

        public static Expression<Func<TOutput>> InlineCalls<TOutput>(this Expression<Func<TOutput>> function)
        {
            Contract.Requires(function != null);
            return CallInlinerCallRewriter.Inline<Func<TOutput>>(function);
        }

        public static Expression<Func<T1, TOutput>> InlineCalls<T1, TOutput>(this Expression<Func<T1, TOutput>> function)
        {
            Contract.Requires(function != null);
            return CallInlinerCallRewriter.Inline<Func<T1, TOutput>>(function);
        }

        public static Expression<Func<T1, T2, TOutput>> InlineCalls<T1, T2, TOutput>(this Expression<Func<T1, T2, TOutput>> function)
        {
            Contract.Requires(function != null);
            return CallInlinerCallRewriter.Inline<Func<T1, T2, TOutput>>(function);
        }

        public static Expression<Func<T1, T2, T3, TOutput>> InlineCalls<T1, T2, T3, TOutput>(this Expression<Func<T1, T2, T3, TOutput>> function)
        {
            Contract.Requires(function != null);
            return CallInlinerCallRewriter.Inline<Func<T1, T2, T3, TOutput>>(function);
        }

        public static Expression<Func<T1, T2, T3, T4, TOutput>> InlineCalls<T1, T2, T3, T4, TOutput>(this Expression<Func<T1, T2, T3, T4, TOutput>> function)
        {
            Contract.Requires(function != null);
            return CallInlinerCallRewriter.Inline<Func<T1, T2, T3, T4, TOutput>>(function);
        }

        /// <summary>
        /// Decodes generated C# text so that a plain search finds every spelling of a name. In an identifier, C# reads
        /// a \u or \U escape as the character it names and ignores formatting characters, as the C# specification's
        /// section on identifiers says. A leading '@' needs nothing, since the name follows it in the text.
        /// </summary>
        internal static string DecodeIdentifiers(string name)
        {
            var key = new StringBuilder();
            for (int i = 0; i < name.Length; i++)
            {
                var digits = name[i] == '\\' && i + 1 < name.Length ? (name[i + 1] == 'u' ? 4 : name[i + 1] == 'U' ? 8 : 0) : 0;
                if (digits > 0 && i + 2 + digits <= name.Length
                    && int.TryParse(name.Substring(i + 2, digits), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var code)
                    && (digits == 4 || (code >= 0 && code <= 0x10FFFF && (code < 0xD800 || code > 0xDFFF))))
                {
                    key.Append(digits == 4 ? ((char)code).ToString() : char.ConvertFromUtf32(code));
                    i += 1 + digits;
                }
                else
                {
                    key.Append(name[i]);
                }
            }

            return new string(key.ToString().Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.Format).ToArray());
        }

        /// <summary>
        /// Given an expression, <paramref name="e"/>, returns a string that
        /// should be acceptable to the C# compiler and which has the same
        /// semantics as <paramref name="e"/>.
        /// </summary>
        public static string ExpressionToCSharp(this Expression e)
        {
            var stringBuilder = new StringBuilder();
            var visitor = new ConvertToCSharp(new StringWriter(stringBuilder, CultureInfo.InvariantCulture));
            visitor.Visit(e);
            var s = stringBuilder.ToString();
            return s;
        }

        /// <summary>
        /// Returns text that identifies <paramref name="e"/> in a cache of generated code. That is its C# text,
        /// which keeps every constant exact, such as a NaN's bits. If <paramref name="e"/> cannot be written as
        /// C#, it is its debug text with a prefix: code generation fails for such an expression anyway, and falls
        /// back or throws by the usual policy, so the cache only records that failure.
        /// </summary>
        public static string CacheKeyText(this Expression e)
        {
            try
            {
                return e.ExpressionToCSharp();
            }
            catch (Exception)
            {
                return "unrendered: " + e.ToString();
            }
        }

        /// <summary>
        /// Given an expression, <paramref name="function"/>, that is a LambdaExpression,
        /// returns the body of the lambda
        /// with all references to parameters replaced by the corresponding string from
        /// <paramref name="arguments"/>.
        /// Note that this can result in an argument being evaluated more than once,
        /// so if it has any side-effects, this changes the semantics
        /// from applying the function to the arguments.
        /// </summary>
        public static string Inline(this LambdaExpression function, params string[] arguments)
        {
            Contract.Requires(function != null);

            var map = new Dictionary<ParameterExpression, string>(arguments.Length);
            for (int i = 0; i < arguments.Length; i++)
            {
                map.Add(function.Parameters[i], arguments[i]);
            }

            return ExpressionToCSharpStringWithParameterSubstitution(function.Body, map);
        }

        /// <summary>
        /// Just like <see cref="ExpressionToCSharp"/>, but while turning the expression
        /// into C# source, replaces all occurrences of any parameter given as a key
        /// in <paramref name="map"/> with the value that parameter is associated with in
        /// <paramref name="map"/>.
        /// Note that this can result in an argument being evaluated more than once,
        /// so if it has any side-effects, this changes the semantics
        /// from applying the function to the arguments.
        /// </summary>
        /// <param name="e"></param>
        /// <param name="map"></param>
        /// <returns></returns>
        public static string ExpressionToCSharpStringWithParameterSubstitution(this Expression e, Dictionary<ParameterExpression, string> map)
        {
            var stringBuilder = new StringBuilder();
            var visitor = new ConvertToCSharpButWithStringParameters(new StringWriter(stringBuilder, CultureInfo.InvariantCulture), map);
            visitor.Visit(e);
            return stringBuilder.ToString();
        }

        public static LambdaExpression RemoveCastToObject(this LambdaExpression lambda)
            => lambda.Body is UnaryExpression body
            && (body.NodeType == ExpressionType.Convert || body.NodeType == ExpressionType.TypeAs)
            && (body.Type == typeof(object))
                ? Expression.Lambda(body.Operand, lambda.Parameters)
                : lambda;

        public static Expression ReplaceParametersInBody(this LambdaExpression lambda, params Expression[] expressions)
            => ParameterSubstituter.Replace(lambda.Parameters, lambda.Body, expressions);
    }

    internal sealed class ConstantExpressionFinder : ExpressionVisitor
    {
        private bool isConstant = true;
        private readonly HashSet<ParameterExpression> parameters;

        private ConstantExpressionFinder(HashSet<ParameterExpression> parameters) => this.parameters = parameters;

        public static bool IsClosedExpression(LambdaExpression function)
        {
            Contract.Requires(function != null);

            var hashSet = new HashSet<ParameterExpression>(function.Parameters);
            var me = new ConstantExpressionFinder(hashSet);
            me.Visit(function.Body);
            return me.isConstant;
        }

        protected override Expression VisitConstant(ConstantExpression node)
        {
            var t = node.Type;
            if (!t.GetTypeInfo().IsPrimitive) this.isConstant = false;
            return base.VisitConstant(node);
        }

        protected override Expression VisitMember(MemberExpression node)
        {
            if (!(node.Expression is MemberExpression)) // if it is a member expression, then let visitor recurse down to the left-most branch
            {
                if (!(node.Expression is ParameterExpression p) || !this.parameters.Contains(p)) this.isConstant = false;
            }
            return base.VisitMember(node);
        }
    }

    internal sealed class CallInlinerCallRewriter : ExpressionVisitor
    {
        // This replaces
        //     .Call CallInliner.Call(.Lambda (PARAMS) => { BODY }, ARGS)
        // with
        //     BODY/(PARAMS->ARGS)
        // i.e. BODY expression where PARAMS are replaced with ARGS substitutions
        public static Expression<TDelegate> Inline<TDelegate>(LambdaExpression lambda)
            => Expression.Lambda<TDelegate>(new CallInlinerCallRewriter().Visit(lambda.Body), lambda.Parameters);

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (node.Method.DeclaringType == typeof(CallInliner))
            {
                var callArguments = node.Arguments;
                var realFunction = (LambdaExpression)Expression.Lambda(callArguments[0]).Compile().DynamicInvoke();
                var realArguments = new Expression[callArguments.Count - 1];
                for (int i = 1; i < callArguments.Count; i++)
                {
                    realArguments[i - 1] = Visit(callArguments[i]);
                }

                return realFunction.ReplaceParametersInBody(realArguments);
            }

            return node;
        }
    }

    internal sealed class EqualityComparer : ExpressionVisitor
    {
        // Each tree has its own scope: the parameters and variables in scope, with the number of their declaration. Two
        // trees can share a parameter object and declare it in different places.
        private readonly Dictionary<ParameterExpression, int> leftScope = new Dictionary<ParameterExpression, int>();
        private readonly Dictionary<ParameterExpression, int> rightScope = new Dictionary<ParameterExpression, int>();
        private int uniqueParameterNumber;

        // How many quotes enclose the nodes being compared. A quoted lambda is data that code can read, names included.
        private int quoteDepth;

        private EqualityComparer() => this.uniqueParameterNumber = 0;

        /// <summary>
        /// Returns true if the two trees are the same, up to the names of the parameters and variables they declare
        /// outside a quoted lambda. A node type that the comparison does not handle, such as a goto or a switch, counts
        /// as different unless both trees share that node object, and so does a pair whose comparison throws. For most
        /// callers that only gives up sharing or an optimization; a join then uses the default comparer, as it does for
        /// any two comparers that may differ.
        /// </summary>
        public static bool IsEqual(Expression e1, Expression e2)
        {
            try
            {
                var me = new EqualityComparer();
                return me.Equals(e1, e2);
            }
            catch (Exception)
            {
                return false;
            }
        }

        // A constructor's member list is optional; two lists match if both are missing or both name the same members.
        private static bool SameMembers(ReadOnlyCollection<MemberInfo> members1, ReadOnlyCollection<MemberInfo> members2)
            => members1 == null ? members2 == null : members2 != null && members1.SequenceEqual(members2);

        private bool Equals(Expression e1, Expression e2)
        {
            // A subtree that both trees share computes the same thing only if its parameters are bound alike in both.
            // A goto in it needs no such check: every loop and label target is compared by object, so a goto that both
            // trees share jumps to the same place in both.
            if (e1 == e2 && (e1 == null || SameBindings(e1))) return true;
            if (e1 == null || e2 == null) return false;
            if (e1.NodeType != e2.NodeType) return false;

            // The type of a node is part of what it computes: a conversion to float and one to double differ.
            if (e1.Type != e2.Type) return false;
            if (e1 is BinaryExpression b1)
            {
                // The method of a user-defined operator is what the node calls, so it must match too.
                var b2 = e2 as BinaryExpression;
                return b1.Method == b2.Method
                    && Equals(b1.Left, b2.Left) && Equals(b1.Right, b2.Right) && Equals(b1.Conversion, b2.Conversion);
            }
            if (e1 is UnaryExpression u1)
            {
                var u2 = e2 as UnaryExpression;
                if (u1.Method != u2.Method) return false;
                if (u1.NodeType != ExpressionType.Quote) return Equals(u1.Operand, u2.Operand);

                // Code can read a quoted lambda as a tree, so inside it the names that are otherwise ignored must match.
                this.quoteDepth++;
                var quoted = Equals(u1.Operand, u2.Operand);
                this.quoteDepth--;
                return quoted;
            }
            if (e1 is ConditionalExpression conditional1)
            {
                var conditional2 = e2 as ConditionalExpression;
                return Equals(conditional1.Test, conditional2.Test) && Equals(conditional1.IfTrue, conditional2.IfTrue) && Equals(conditional1.IfFalse, conditional2.IfFalse);
            }
            if (e1 is ConstantExpression constant1)
            {
                var constant2 = e2 as ConstantExpression;

                // double.Equals and float.Equals count every NaN as equal and 0.0 as equal to -0.0, but code can tell
                // them apart, so floating-point constants are compared by their bits.
                if (constant1.Value is double d1 && constant2.Value is double d2) return BitConverter.DoubleToInt64Bits(d1) == BitConverter.DoubleToInt64Bits(d2);
                if (constant1.Value is float f1 && constant2.Value is float f2) return BitConverter.SingleToInt32Bits(f1) == BitConverter.SingleToInt32Bits(f2);

                // Equals also ignores a decimal's scale, a DateTime's kind and a DateTimeOffset's offset, which code can read.
                if (constant1.Value is decimal m1 && constant2.Value is decimal m2) return decimal.GetBits(m1).SequenceEqual(decimal.GetBits(m2));
                if (constant1.Value is DateTimeOffset o1 && constant2.Value is DateTimeOffset o2) return o1.EqualsExact(o2);

                // A DateTime's ToBinary keeps its kind, and which of two ambiguous local hours it is, but converts a local
                // time to UTC: a time in a spring-forward gap and the time one gap later give one value, so Ticks must
                // match too.
                if (constant1.Value is DateTime t1 && constant2.Value is DateTime t2) return t1.Ticks == t2.Ticks && t1.ToBinary() == t2.ToBinary();
                return constant1.Value == null ? constant2.Value == null : constant1.Value.Equals(constant2.Value);
            }
            if (e1 is ParameterExpression param1)
            {
                var param2 = e2 as ParameterExpression;
                return this.leftScope[param1] == this.rightScope[param2];
            }
            if (e1 is IndexExpression index1)
            {
                var index2 = e2 as IndexExpression;
                return index1.Indexer == index2.Indexer && Equals(index1.Object, index2.Object) && Equals(index1.Arguments, index2.Arguments);
            }
            if (e1 is InvocationExpression invoke1)
            {
                var invoke2 = e2 as InvocationExpression;
                return Equals(invoke1.Expression, invoke2.Expression) && Equals(invoke1.Arguments, invoke2.Arguments);
            }
            if (e1 is LambdaExpression lambda1)
            {
                var lambda2 = e2 as LambdaExpression;
                if (!lambda1.ReturnType.Equals(lambda2.ReturnType)) return false;
                if (lambda1.Parameters.Count != lambda2.Parameters.Count) return false;

                // A lambda's name and TailCall do not change what it returns, but code can read them from a quoted
                // lambda. The C# compiler sets neither, so comparing them everywhere costs its lambdas nothing.
                if (lambda1.Name != lambda2.Name) return false;
                if (lambda1.TailCall != lambda2.TailCall) return false;
                if (!Declare(lambda1.Parameters, lambda2.Parameters, out var savedLeft, out var savedRight)) return false;
                var result = Equals(lambda1.Body, lambda2.Body);
                Restore(this.leftScope, savedLeft);
                Restore(this.rightScope, savedRight);
                return result;
            }
            if (e1 is MemberExpression member1)
            {
                var member2 = e2 as MemberExpression;
                return member1.Member.Equals(member2.Member) && Equals(member1.Expression, member2.Expression);
            }
            if (e1 is MethodCallExpression mc1)
            {
                var mc2 = e2 as MethodCallExpression;
                return mc1.Method.Equals(mc2.Method) && Equals(mc1.Object, mc2.Object) && Equals(mc1.Arguments, mc2.Arguments);
            }
            if (e1 is NewExpression new1)
            {
                var new2 = e2 as NewExpression;

                // Members names the properties that the arguments fill. It does not change the object built, but code
                // can read it from a quoted lambda, so it is compared too.
                if (!SameMembers(new1.Members, new2.Members)) return false;
                return new1.Constructor == null
                    ? new2.Constructor == null
                    : new1.Constructor.Equals(new2.Constructor) && Equals(new1.Arguments, new2.Arguments);
            }
            if (e1 is NewArrayExpression newarr1)
            {
                var newarr2 = e2 as NewArrayExpression;
                return newarr1.Type.Equals(newarr2.Type) && Equals(newarr1.Expressions, newarr2.Expressions);
            }
            if (e1 is MemberInitExpression memInit1)
            {
                var memInit2 = e2 as MemberInitExpression;
                return Equals(memInit1.NewExpression, memInit2.NewExpression) && memInit1.Bindings.Count == memInit2.Bindings.Count
                    && memInit1.Bindings.Zip(memInit2.Bindings, (a, b) => Tuple.Create(a, b)).All(r => Equals(r.Item1, r.Item2));
            }
            if (e1 is BlockExpression block1)
            {
                var block2 = e2 as BlockExpression;
                if (block1.Variables.Count != block2.Variables.Count) return false;

                // A block's variables are declared like a lambda's parameters, so two blocks written the same way match.
                if (!Declare(block1.Variables, block2.Variables, out var savedLeft, out var savedRight)) return false;
                var result = Equals(block1.Expressions, block2.Expressions);
                Restore(this.leftScope, savedLeft);
                Restore(this.rightScope, savedRight);
                return result;
            }
            if (e1 is LoopExpression loop1)
            {
                var loop2 = e2 as LoopExpression;

                // A goto names its target by object, and two targets with the same name can belong to different loops.
                // So a loop's break and continue labels match only if they are the same target, or both are missing.
                return loop1.BreakLabel == loop2.BreakLabel && loop1.ContinueLabel == loop2.ContinueLabel && Equals(loop1.Body, loop2.Body);
            }
            if (e1 is LabelExpression label1)
            {
                var label2 = e2 as LabelExpression;

                // A goto names its label by object, so two labels match only if they are the same target.
                return Equals(label1.DefaultValue, label2.DefaultValue) && label1.Target == label2.Target;
            }
            if (e1 is ListInitExpression listInit1)
            {
                var listInit2 = e2 as ListInitExpression;
                return Equals(listInit1.NewExpression, listInit2.NewExpression) && listInit1.Initializers.Count == listInit2.Initializers.Count
                    && Enumerable.Range(0, listInit1.Initializers.Count).All(o => listInit1.Initializers[o].AddMethod == listInit2.Initializers[o].AddMethod
                        && Equals(listInit1.Initializers[o].Arguments, listInit2.Initializers[o].Arguments));
            }
            return false;
        }

        // True if every parameter that a shared subtree uses is bound to the same declaration in both trees, or in neither.
        private bool SameBindings(Expression shared)
        {
            if (this.leftScope.Count == 0 && this.rightScope.Count == 0) return true;
            foreach (var parameter in ParameterCollector.Collect(shared))
            {
                var inLeft = this.leftScope.TryGetValue(parameter, out var left);
                var inRight = this.rightScope.TryGetValue(parameter, out var right);
                if (inLeft != inRight || left != right) return false;
            }

            return true;
        }

        // Gives the i-th parameter or variable that each of two lambdas or blocks declares one number, each in its own
        // tree's scope, and returns what each scope held before, so that Restore can undo a declaration that shadows an
        // enclosing one. Returns false, declaring nothing, if one parameter object is declared at different places in the
        // two lists: the trees would then bind it differently, so they count as different. It also returns false if two
        // parameters at one place have different types: a lambda can declare a parameter of a type its delegate's
        // parameter converts to, such as object for string. Inside a quoted lambda it also returns false if two
        // parameters at one place have different names.
        private bool Declare(
            ReadOnlyCollection<ParameterExpression> first,
            ReadOnlyCollection<ParameterExpression> second,
            out List<KeyValuePair<ParameterExpression, int?>> savedLeft,
            out List<KeyValuePair<ParameterExpression, int?>> savedRight)
        {
            savedLeft = new List<KeyValuePair<ParameterExpression, int?>>();
            savedRight = new List<KeyValuePair<ParameterExpression, int?>>();
            for (int i = 0; i < first.Count; i++)
            {
                var j = second.IndexOf(first[i]);
                if (j >= 0 && j != i) return false;
                if (first[i].Type != second[i].Type) return false;
                if (this.quoteDepth > 0 && first[i].Name != second[i].Name) return false;
            }

            for (int i = 0; i < first.Count; i++)
            {
                savedLeft.Add(Bind(this.leftScope, first[i]));
                savedRight.Add(Bind(this.rightScope, second[i]));
                this.uniqueParameterNumber++;
            }

            return true;
        }

        private KeyValuePair<ParameterExpression, int?> Bind(Dictionary<ParameterExpression, int> scope, ParameterExpression parameter)
        {
            var saved = new KeyValuePair<ParameterExpression, int?>(parameter, scope.TryGetValue(parameter, out var old) ? old : (int?)null);
            scope[parameter] = this.uniqueParameterNumber;
            return saved;
        }

        private void Restore(Dictionary<ParameterExpression, int> scope, List<KeyValuePair<ParameterExpression, int?>> saved)
        {
            for (int i = saved.Count - 1; i >= 0; i--)
            {
                if (saved[i].Value.HasValue) scope[saved[i].Key] = saved[i].Value.Value;
                else scope.Remove(saved[i].Key);
            }
        }

        private bool Equals(ReadOnlyCollection<Expression> list1, ReadOnlyCollection<Expression> list2)
        {
            if (list1.Count != list2.Count) return false;
            for (int i = 0; i < list1.Count; i++)
            {
                if (!Equals(list1[i], list2[i])) return false;
            }
            return true;
        }

        private bool Equals(MemberBinding mb1, MemberBinding mb2)
        {
            if (mb1.Member != mb2.Member) return false;
            switch (mb1.BindingType)
            {
                case MemberBindingType.Assignment:
                    {
                        if (mb2.BindingType != MemberBindingType.Assignment) return false;
                        var a1 = mb1 as MemberAssignment;
                        var a2 = mb2 as MemberAssignment;
                        return Equals(a1.Expression, a2.Expression);
                    }
                case MemberBindingType.ListBinding:
                    {
                        if (mb2.BindingType != MemberBindingType.ListBinding) return false;
                        var l1 = mb1 as MemberListBinding;
                        var l2 = mb2 as MemberListBinding;
                        return l1.Initializers.Count == l2.Initializers.Count
                            && Enumerable.Range(0, l1.Initializers.Count).All(o => l1.Initializers[o].AddMethod == l2.Initializers[o].AddMethod && Equals(l1.Initializers[o].Arguments, l2.Initializers[o].Arguments));
                    }
                case MemberBindingType.MemberBinding:
                    {
                        if (mb2.BindingType != MemberBindingType.MemberBinding) return false;
                        var v1 = mb1 as MemberMemberBinding;
                        var v2 = mb2 as MemberMemberBinding;
                        return v1.Bindings.Count == v2.Bindings.Count
                            && Enumerable.Range(0, v1.Bindings.Count).All(o => Equals(v1.Bindings[o], v2.Bindings[o]));
                    }
                default: throw new InvalidOperationException("Switch statement meant to be exhaustive.");
            }
        }

        // Collects the parameters and variables that a subtree uses.
        private sealed class ParameterCollector : ExpressionVisitor
        {
            private readonly HashSet<ParameterExpression> found = new HashSet<ParameterExpression>();

            public static HashSet<ParameterExpression> Collect(Expression tree)
            {
                var collector = new ParameterCollector();
                collector.Visit(tree);
                return collector.found;
            }

            protected override Expression VisitParameter(ParameterExpression node)
            {
                this.found.Add(node);
                return node;
            }
        }
    }

    internal sealed class VariableFinder : ExpressionVisitor
    {
        private readonly List<object> foundVariables = new List<object>();

        public static List<object> Find(Expression exp)
        {
            var v = new VariableFinder();
            v.Visit(exp);
            return v.foundVariables;
        }

        protected override Expression VisitMember(MemberExpression node)
        {
            // Looking for pattern Constant.Member, where Constant is not a primitive
            if (node.Expression != null
                && node.Expression.NodeType == ExpressionType.Constant
                && node.Member is FieldInfo
                && !node.Expression.Type.GetTypeInfo().IsPrimitive)
            {
                var c = (ConstantExpression)node.Expression;
                var f = (FieldInfo)node.Member;
                this.foundVariables.Add(f.GetValue(c.Value));
            }
            return node;
        }
    }

    internal sealed class ParameterSubstituter : ExpressionVisitor
    {
        private readonly Dictionary<ParameterExpression, Expression> arguments;

        public static Expression InlineInvocation(InvocationExpression invokeExpression)
        {
            if (!(invokeExpression.Expression is LambdaExpression lambda)) return invokeExpression;
            var map = new Dictionary<ParameterExpression, Expression>(invokeExpression.Arguments.Count);
            for (int i = 0; i < invokeExpression.Arguments.Count; i++)
            {
                map.Add(lambda.Parameters[i], invokeExpression.Arguments[i]);
            }
            var visitor = new ParameterSubstituter(map);
            return visitor.Visit(lambda.Body);
        }

        public static Expression Replace(ParameterExpression eOld, Expression eNew, Expression expression)
            => new ParameterSubstituter(new Dictionary<ParameterExpression, Expression> { { eOld, eNew } }).Visit(expression);

        public static Expression Replace(ReadOnlyCollection<ParameterExpression> parameters, Expression expression, params Expression[] substitutes)
        {
            var dictionary = new Dictionary<ParameterExpression, Expression>();
            for (int i = 0; i < Math.Min(parameters.Count, substitutes.Length); i++) dictionary.Add(parameters[i], substitutes[i]);
            return new ParameterSubstituter(dictionary).Visit(expression);
        }

        public static Expression<Func<TPayload, PartitionKey<TPartitionKey>>> AddPartitionKey<TPartitionKey, TPayload>(
            Expression<Func<TPayload, TPartitionKey>> expression)
        {
            // payload => new PartitionKey<TPartitionKey>(<the extractor's body>), over the extractor's own parameter.
            Expression<Func<TPartitionKey, PartitionKey<TPartitionKey>>> box = (o) => new PartitionKey<TPartitionKey>(o);
            var newBody = Replace(box.Parameters[0], expression.Body, box.Body);
            return Expression.Lambda<Func<TPayload, PartitionKey<TPartitionKey>>>(newBody, expression.Parameters);
        }

        private ParameterSubstituter(Dictionary<ParameterExpression, Expression> arguments)
            => this.arguments = new Dictionary<ParameterExpression, Expression>(arguments);

        protected override Expression VisitParameter(ParameterExpression node)
            => this.arguments.TryGetValue(node, out var replacement)
                ? replacement
                : base.VisitParameter(node);
    }

    /// <summary>
    /// Emits C# source code equivalent to expression trees.
    /// </summary>
    internal class ConvertToCSharp : ExpressionVisitor
    {
        public readonly TextWriter writer;
        private readonly HashSet<ExpressionType> nonExpressionFeatures = new HashSet<ExpressionType>
        {
            ExpressionType.Loop,
            ExpressionType.Block
        };

        public ConvertToCSharp(TextWriter writer) => this.writer = writer ?? throw new ArgumentNullException(nameof(writer));

        private new void Visit(ReadOnlyCollection<Expression> es)
        {
            this.writer.Write("(");
            var first = true;
            foreach (var e in es)
            {
                if (!first) this.writer.Write(", ");
                first = false;
                Visit(e);
            }

            this.writer.Write(")");
        }

        private void Visit(ReadOnlyCollection<ParameterExpression> ps)
        {
            foreach (var p in ps)
            {
                var typeName = GetTypeName(p.Type);
                this.writer.Write(typeName);
                this.writer.Write(" ");
                this.writer.Write(p.Name);
                this.writer.Write(";");
            }
        }

        public override Expression Visit(Expression node) => base.Visit(node);

        protected override Expression VisitBinary(BinaryExpression node)
        {
            if (!IsOperatorMethodCSharpBinds(node) || !KeepsItsOperands(node))
            {
                WriteDeclined(node, new[] { node.Left, node.Right });
                return null;
            }

            if (!node.NodeType.ToString().Contains("Assign"))
            {
                this.writer.Write("(");
            }
            Visit(node.Left);
            Visit(node.NodeType);
            Visit(node.Right);
            if (!node.NodeType.ToString().Contains("Assign"))
            {
                this.writer.Write(")");
            }
            return null;
        }

        protected override Expression VisitBlock(BlockExpression node)
        {
            this.writer.WriteLine("{");
            Visit(node.Variables);
            foreach (var e in node.Expressions)
            {
                Visit(e);
                this.writer.WriteLine(";");
            }

            this.writer.WriteLine("}");
            return null;
        }

        protected override CatchBlock VisitCatchBlock(CatchBlock node)
        {
            this.writer.Write(node.ToString());
            return base.VisitCatchBlock(node);
        }

        // Thousands of nested conditionals fit on the stack only if each level uses little of it. So this is apart from
        // VisitConditional, and a conditional inside a declined node, which cannot compile anyway, is written as usual.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private bool IsDeclined(ConditionalExpression node)
        {
            if (this.isInDeclinedNode || node.Type == typeof(void) || TextType(node) != null) return false;
            WriteDeclined(node, new[] { node.Test, node.IfTrue, node.IfFalse });
            return true;
        }

        protected override Expression VisitConditional(ConditionalExpression node)
        {
            if (IsDeclined(node)) return null;
            if (node.Type != typeof(void)
                && !this.nonExpressionFeatures.Contains(node.IfTrue.NodeType)
                && !this.nonExpressionFeatures.Contains(node.IfFalse.NodeType))
            {
                this.writer.Write("(");
                base.Visit(node.Test);
                this.writer.Write(" ? ");
                base.Visit(node.IfTrue);
                this.writer.Write(" : ");
                base.Visit(node.IfFalse);
                this.writer.Write(")");
            }
            else
            {
                this.writer.Write("if (");
                base.Visit(node.Test);
                this.writer.Write(") { ");
                base.Visit(node.IfTrue);
                this.writer.Write(" }");
                if (node.IfFalse != null && !(node.IfFalse.NodeType == ExpressionType.Default && node.IfFalse.Type.Equals(typeof(void))))
                {
                    this.writer.Write(" else { ");
                    base.Visit(node.IfFalse);
                    this.writer.Write(" }");
                }
            }
            return null;
        }

        protected override Expression VisitConstant(ConstantExpression node)
        {
            var t = node.Type;
            var v = node.Value;
            var literal = LiteralText(v);
            if (literal != null)
            {
                this.writer.Write(literal);
                return null;
            }
            var typeInfo = t.GetTypeInfo();
            if (typeof(Type).GetTypeInfo().IsAssignableFrom(typeInfo))
            {
                this.writer.Write("typeof({0})", GetTypeName((Type)v));
                return null;
            }
            if (v == null)
            {
                this.writer.Write("null");
                return null;
            }

            // Equals can ignore state, such as DateTime.Kind.
            var equalsDefault = !typeInfo.IsPrimitive && typeInfo.IsValueType && Nullable.GetUnderlyingType(t) == null && v.Equals(Activator.CreateInstance(t));
            var text = equalsDefault ? $"default({GetTypeName(t)})" : Convert.ToString(v, CultureInfo.InvariantCulture);
            if (equalsDefault && HoldsOnlyZeros(v))
            {
                this.writer.Write(text);
                return null;
            }

            // A ToString() can be C# for another value, as a BigInteger's is for an int. Its text is kept, quoted, for cache keys.
            this.writer.Write("(" + DeclinedNodeName(node) + "(" + LiteralText(text ?? string.Empty) + "), 1 / 0)");
            return null;
        }

        /// <summary>
        /// Returns C# source that the compiler reads back as exactly <paramref name="value"/>, with the
        /// same type, if that type has a C# literal form: <see cref="bool"/>, <see cref="char"/>,
        /// <see cref="string"/>, a built-in numeric type or an enum. Returns null for any other type and for null.
        /// The text never depends on the current culture.
        /// </summary>
        internal static string LiteralText(object value)
        {
            if (value == null) return null;
            var type = value.GetType();
            if (type.GetTypeInfo().IsEnum)
            {
                var underlying = Enum.GetUnderlyingType(type);
                return "((" + GetTypeName(type) + ")" + LiteralText(Convert.ChangeType(value, underlying, CultureInfo.InvariantCulture)) + ")";
            }

            switch (value)
            {
                case bool b: return b ? "true" : "false";
                case char c: return CharLiteral(c);
                case string s: return SyntaxFactory.LiteralExpression(SyntaxKind.StringLiteralExpression, SyntaxFactory.Literal(s)).ToString();
                case sbyte n: return "((sbyte)" + Invariant(n) + ")";
                case byte n: return "((byte)" + Invariant(n) + ")";
                case short n: return "((short)" + Invariant(n) + ")";
                case ushort n: return "((ushort)" + Invariant(n) + ")";
                case int n: return Signed(Invariant(n));
                case uint n: return Invariant(n) + "U";
                case long n: return Signed(Invariant(n) + "L");
                case ulong n: return Invariant(n) + "UL";
                case float f:
                    if (float.IsNaN(f))
                    {
                        // A NaN other than float.NaN keeps its sign and payload by being rebuilt from its bits.
                        var bits = BitConverter.SingleToInt32Bits(f);
                        return bits == BitConverter.SingleToInt32Bits(float.NaN)
                            ? "float.NaN"
                            : "global::System.BitConverter.Int32BitsToSingle(" + Signed(Invariant(bits)) + ")";
                    }
                    if (float.IsPositiveInfinity(f)) return "float.PositiveInfinity";
                    if (float.IsNegativeInfinity(f)) return "float.NegativeInfinity";
                    return Signed(f.ToString("R", CultureInfo.InvariantCulture) + "F");
                case double d:
                    if (double.IsNaN(d))
                    {
                        var bits = BitConverter.DoubleToInt64Bits(d);
                        return bits == BitConverter.DoubleToInt64Bits(double.NaN)
                            ? "double.NaN"
                            : "global::System.BitConverter.Int64BitsToDouble(" + Signed(Invariant(bits) + "L") + ")";
                    }
                    if (double.IsPositiveInfinity(d)) return "double.PositiveInfinity";
                    if (double.IsNegativeInfinity(d)) return "double.NegativeInfinity";
                    return Signed(d.ToString("R", CultureInfo.InvariantCulture) + "D");
                case decimal m:
                    {
                        // Formatting drops the sign of a negative zero, and the compiler folds -0M to a positive
                        // zero, so a negative zero is rebuilt with its sign and scale.
                        var flags = decimal.GetBits(m)[3];
                        var negativeZero = m == 0m && flags < 0;
                        return negativeZero
                            ? "new global::System.Decimal(0, 0, 0, true, " + Invariant((flags >> 16) & 0xFF) + ")"
                            : Signed(Invariant(m) + "M");
                    }
                default: return null;
            }
        }

        private static string Invariant(IFormattable n) => n.ToString(null, CultureInfo.InvariantCulture);

        // A negative literal is parenthesized. After a cast to a named type, such as an enum, an unparenthesized
        // minus would read as a subtraction.
        private static string Signed(string literal) => literal[0] == '-' ? "(" + literal + ")" : literal;

        // Printable ASCII is written as itself, other characters as \u escapes.
        private static string CharLiteral(char c)
            => c >= ' ' && c <= '~' && c != '\'' && c != '\\'
            ? "'" + c + "'"
            : string.Format(CultureInfo.InvariantCulture, "'\\u{0:X4}'", (int)c);

        protected override Expression VisitDebugInfo(DebugInfoExpression node)
        {
            this.writer.Write(node.ToString());
            return base.VisitDebugInfo(node);
        }

        protected override Expression VisitDefault(DefaultExpression node)
        {
            this.writer.Write(node.ToString());
            return base.VisitDefault(node);
        }

        protected override ElementInit VisitElementInit(ElementInit node)
        {
            this.writer.Write(node.ToString());
            return base.VisitElementInit(node);
        }

        protected override Expression VisitExtension(Expression node)
        {
            this.writer.Write(node.ToString());
            return base.VisitExtension(node);
        }

        protected override Expression VisitGoto(GotoExpression node)
        {
            if (node.Kind == GotoExpressionKind.Break)
            {
                this.writer.Write("break;");
                return null;
            }
            throw new NotImplementedException();
        }

        protected override Expression VisitIndex(IndexExpression node)
        {
            // An index that C# does not read as the parameter's type could pick another indexer, even one with only a setter. An
            // array's element takes its type from the receiver.
            var parameters = node.Indexer?.GetIndexParameters();
            if ((parameters == null ? IsTextOfAnotherType(node.Object) : !FindsMember(node.Object, node.Indexer))
                || (parameters != null && node.Arguments.Where((a, i) => IsWrittenAsNull(a) || IsUntypedLambda(AsBody(a)) || TextType(a) != parameters[i].ParameterType).Any()))
            {
                WriteDeclined(node, new[] { node.Object }.Concat(node.Arguments));
                return null;
            }

            Visit(node.Object);
            this.writer.Write("[");
            var first = true;
            foreach (var arg in node.Arguments)
            {
                if (!first) this.writer.Write(", ");
                first = false;
                Visit(arg);
            }

            this.writer.Write("]");
            return null;
        }

        protected override Expression VisitInvocation(InvocationExpression node)
        {
            var inlinedLambda = AsBody(node);
            if (!(inlinedLambda is InvocationExpression))
            {
                Visit(inlinedLambda);
                return null;
            }

            this.writer.Write("Invoke(");
            base.Visit(node.Expression);
            this.writer.Write(",");
            Visit(node.Arguments);
            this.writer.Write(")");
            return null;
        }

        protected override Expression VisitLabel(LabelExpression node)
        {
            this.writer.Write(node.ToString());
            return base.VisitLabel(node);
        }

        protected override LabelTarget VisitLabelTarget(LabelTarget node)
        {
            this.writer.Write(node.Name);
            return null;
        }

        protected override Expression VisitLambda<T>(Expression<T> node)
        {
            this.writer.Write("(");
            if (node.Parameters.Count == 1) base.Visit(node.Parameters.ElementAt(0));
            else
            {
                var first = true;
                this.writer.Write("(");
                foreach (var p in node.Parameters)
                {
                    if (!first) this.writer.Write(",");
                    base.Visit(p);
                    first = false;
                }

                this.writer.Write(")");
            }

            this.writer.Write(" => ");
            base.Visit(node.Body);
            this.writer.Write(")");
            return null;
        }

        protected override Expression VisitListInit(ListInitExpression node)
        {
            if (!IsListInitCSharpBinds(node))
            {
                WriteDeclined(node, node.NewExpression.Arguments.Concat(node.Initializers.SelectMany(i => i.Arguments)));
                return null;
            }

            Visit(node.NewExpression);
            this.writer.Write("{");
            int j = 0;
            foreach (var i in node.Initializers)
            {
                if (j++ > 0) this.writer.Write(", ");
                if (i.Arguments.Count > 1) this.writer.Write(" {");
                this.writer.Write(" ");
                VisitCommaDelimitedList(i.Arguments);
                if (i.Arguments.Count > 1) this.writer.Write(" }");
            }

            this.writer.Write("}");
            return null;
        }

        protected override Expression VisitLoop(LoopExpression node)
        {
            this.writer.Write("while (true) {");
            base.Visit(node.Body);
            this.writer.Write("}");
            if (!string.IsNullOrEmpty(node.BreakLabel.Name))
            {
                this.writer.Write(node.BreakLabel.Name);
                this.writer.Write(": /* nothing to do */");
            }
            return null;
        }

        protected override Expression VisitMember(MemberExpression node)
        {
            if (node.Expression != null && !FindsMember(node.Expression, node.Member))
            {
                WriteDeclined(node, new[] { node.Expression });
                return null;
            }

            if (node.Expression != null) Visit(node.Expression);
            else
                this.writer.Write(GetTypeName(node.Member.DeclaringType));
            this.writer.Write(".");
            this.writer.Write(node.Member.Name);
            return null;
        }

        protected override MemberAssignment VisitMemberAssignment(MemberAssignment node)
        {
            this.writer.Write(node.Member.Name);
            this.writer.Write(" = ");
            Visit(node.Expression);
            return null;
        }

        protected override MemberBinding VisitMemberBinding(MemberBinding node)
            => base.VisitMemberBinding(node); // taken care of by VisitMemberAssignment, but what if there are other subtypes of MemberBinding?

        protected override Expression VisitMemberInit(MemberInitExpression node)
        {
            Visit(node.NewExpression);
            var first = true;
            this.writer.Write("{");
            foreach (var b in node.Bindings)
            {
                if (!first) this.writer.Write(", ");
                VisitMemberBinding(b);
                first = false;
            }

            this.writer.Write("}");
            return null;
        }

        protected override MemberListBinding VisitMemberListBinding(MemberListBinding node)
        {
            this.writer.Write(node.ToString());
            return base.VisitMemberListBinding(node);
        }

        protected override MemberMemberBinding VisitMemberMemberBinding(MemberMemberBinding node)
        {
            this.writer.Write(node.ToString());
            return base.VisitMemberMemberBinding(node);
        }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (!IsMethodCSharpBinds(node))
            {
                WriteDeclined(node, node.Object == null ? (IEnumerable<Expression>)node.Arguments : new[] { node.Object }.Concat(node.Arguments));
                return null;
            }

            var isIndexer = node.Method.IsSpecialName && node.Method.Name.Equals("get_Item");
            if (node.Object != null)
            {
                Visit(node.Object);
                if (!isIndexer) this.writer.Write(".");
            }
            else
            {
                this.writer.Write(GetTypeName(node.Method.DeclaringType));
                this.writer.Write(".");
            }
            if (isIndexer)
            {
                this.writer.Write("[");
            }
            else
            {
                this.writer.Write(node.Method.Name);
                this.writer.Write("(");
            }
            var first = true;
            var byRef = new List<bool>();
            foreach (var param in node.Method.GetParameters())
            {
                // MemberEquality's and PropertyEquality's in parameters take their arguments with no keyword: C# passes
                // them by reference, through a temporary when the argument is not a variable.
                byRef.Add(param.ParameterType.IsByRef && !(param.IsIn && ExpressionExtensions.IsComparisonByReference(node.Method)));
            }

            var iter = 0;
            foreach (var arg in node.Arguments)
            {
                if (!first) this.writer.Write(", ");
                first = false;
                if (byRef[iter]) this.writer.Write("ref ");
                iter++;
                Visit(arg);
            }

            if (isIndexer)
                this.writer.Write("]");
            else
                this.writer.Write(")");
            return null;
        }

        protected override Expression VisitNew(NewExpression node)
        {
            if (!IsConstructorCSharpBinds(node))
            {
                WriteDeclined(node, node.Arguments);
                return null;
            }

            this.writer.Write("new ");
            var isAnon = node.Type.IsAnonymousType();
            List<string> anonymousTypePropertyNames = null;
            if (isAnon)
            {
                this.writer.Write("{");
                anonymousTypePropertyNames = new List<string>(node.Type.GetRuntimeProperties().Select(p => p.Name));
            }
            else
            {
                var typeName = GetTypeName(node.Type);
                this.writer.Write(typeName);
                this.writer.Write("(");
            }
            var i = 0;
            foreach (var arg in node.Arguments)
            {
                if (i > 0) this.writer.Write(", ");
                if (isAnon) this.writer.Write("{0} = ", anonymousTypePropertyNames[i]);
                Visit(arg);
                i++;
            }

            if (isAnon)
                this.writer.Write("}");
            else
                this.writer.Write(")");
            return null;
        }

        protected override Expression VisitNewArray(NewArrayExpression node)
        {
            if (DeclinedNodeTypes.Contains(node.NodeType))
            {
                WriteDeclined(node, node.Expressions);
                return null;
            }

            this.writer.Write("new {0} {{ ", GetTypeName(node.Type));
            VisitCommaDelimitedList(node.Expressions);

            if (node.Expressions.Count > 0) this.writer.Write(" ");

            this.writer.Write("}");
            return null;
        }

        protected override Expression VisitParameter(ParameterExpression node)
        {
            this.writer.Write(node.ToString());
            return base.VisitParameter(node);
        }

        protected override Expression VisitRuntimeVariables(RuntimeVariablesExpression node)
        {
            this.writer.Write(node.ToString());
            return base.VisitRuntimeVariables(node);
        }

        protected override Expression VisitSwitch(SwitchExpression node)
        {
            this.writer.Write(node.ToString());
            return base.VisitSwitch(node);
        }

        protected override SwitchCase VisitSwitchCase(SwitchCase node)
        {
            this.writer.Write(node.ToString());
            return base.VisitSwitchCase(node);
        }

        protected override Expression VisitTry(TryExpression node)
        {
            this.writer.Write(node.ToString());
            return base.VisitTry(node);
        }

        protected override Expression VisitTypeBinary(TypeBinaryExpression node)
        {
            this.writer.Write(node.ToString());
            return base.VisitTypeBinary(node);
        }

        protected override Expression VisitUnary(UnaryExpression node)
        {
            if (!IsOperatorMethodCSharpBinds(node) || !KeepsItsOperand(node))
            {
                WriteDeclined(node, new[] { node.Operand });
                return null;
            }

            this.writer.Write("(");

            if (node.NodeType == ExpressionType.Convert)
            {
                this.writer.Write("(");
                this.writer.Write(GetTypeName(node.Type));
                this.writer.Write(")");
                Visit(node.Operand);
            }
            else
            {
                Visit(node.NodeType);
                Visit(node.Operand);
            }

            this.writer.Write(")");
            return null;
        }

        private static string GetTypeName(Type type) => type.GetCSharpSourceSyntax();

        // Remembered for each node, because every level of a nested expression asks again about the levels below it.
        private static readonly ConditionalWeakTable<InvocationExpression, Expression> Bodies = new ConditionalWeakTable<InvocationExpression, Expression>();
        private static readonly ConditionalWeakTable<Expression, StrongBox<(Type Type, bool InInt)>> Written = new ConditionalWeakTable<Expression, StrongBox<(Type Type, bool InInt)>>();

        // Finds the innermost answers first, from a list. Recursion over thousands of levels would overflow the stack.
        private static (Type Type, bool InInt) AsText(Expression e)
        {
            if (Written.TryGetValue(e, out var written)) return written.Value;
            var waiting = new Stack<Expression>();
            waiting.Push(e);
            while (waiting.TryPeek(out var next))
            {
                var parts = PartsOf(AsBody(next)).Where(p => !Written.TryGetValue(p, out _)).ToList();
                parts.ForEach(waiting.Push);

                // A delegate that is given itself has no end when inlined.
                if (waiting.Count > 100_000) throw new InvalidOperationException("The expression is nested too deeply to write as C#.");
                if (parts.Count > 0) continue;
                written = Written.GetValue(waiting.Pop(), x => new StrongBox<(Type Type, bool InInt)>((FindTextType(x), FindIsComputedInInt(x))));
            }

            return written.Value;
        }

        // The parts whose text can decide the type of the whole.
        private static Expression[] PartsOf(Expression e)
            => e is ConditionalExpression c ? new[] { c.IfTrue, c.IfFalse }
            : e is BinaryExpression b ? new[] { b.Left, b.Right }
            : e is UnaryExpression u && u.Operand != null ? new[] { u.Operand }
            : Array.Empty<Expression>();

        // An estimate of the type C# gives an expression as this visitor writes it, or null if it cannot tell. Where the
        // difference matters, decline the node; a cast could make text compile that did not, and end a fallback.
        private static Type TextType(Expression e) => AsText(e).Type;

        private static Type FindTextType(Expression e)
        {
            switch (AsBody(e))
            {
                case ConstantExpression c when c.Value is Type:
                    return typeof(Type);
                case ConstantExpression c when c.Value != null:
                    return c.Value.GetType();
                case ConditionalExpression c when c.Type != typeof(void):
                    var one = BranchType(c.IfTrue, c.IfFalse);
                    var other = BranchType(c.IfFalse, c.IfTrue);
                    if (one == null || other == null) return null;
                    if (IsWrittenAsNull(c.IfTrue)) return CanBeNull(other) ? other : null;
                    if (IsWrittenAsNull(c.IfFalse)) return CanBeNull(one) ? one : null;
                    if (FindIsComputedInInt(c) && !CanBeNull(one) && !CanBeNull(other)) return typeof(int);
                    return WiderOf(one, other);
                case BinaryExpression b when b.NodeType == ExpressionType.Coalesce:
                    var left = TextType(b.Left);
                    var right = BranchType(b.Right, b.Left);
                    if (left == null || right == null) return null;
                    var both = IsWrittenAsNull(b.Left) ? right : IsWrittenAsNull(b.Right) ? left : Nullable.GetUnderlyingType(left) == right ? right : WiderOf(left, right);

                    // Of a null double? and an int?, C# makes an int?, where the tree converts the result to a double?.
                    return !b.Type.IsValueType || (both != null && OperandType(both, true) == OperandType(b.Type, true)) ? both : null;
                case BinaryExpression b when b.IsLifted && ArithmeticNodeTypes.Contains(b.NodeType):
                    return IsWrittenAsPlainValue(b.Left) && IsWrittenAsPlainValue(b.Right) ? Nullable.GetUnderlyingType(b.Type) : b.Type;
                case UnaryExpression u when FindIsComputedInInt(u):
                    return typeof(int);
                case UnaryExpression u when u.NodeType != ExpressionType.Convert && u.Operand != null && u.Method == null && Nullable.GetUnderlyingType(u.Type) != null:
                    return IsWrittenAsPlainValue(u.Operand) ? Nullable.GetUnderlyingType(u.Type) : u.Type;
                case Expression body:
                    return body.Type;
                default:
                    return null;
            }
        }

        // C# gives a lambda in one branch the type of the other branch, which has to be the lambda's type in the tree.
        private static Type BranchType(Expression branch, Expression other)
            => !IsUntypedLambda(AsBody(branch)) ? TextType(branch)
            : !IsUntypedLambda(AsBody(other)) && TextType(other) == AsBody(branch).Type ? TextType(other) : null;

        // An invoked lambda is written as its body, with the arguments in place of the parameters.
        private static Expression AsBody(Expression e) => e is InvocationExpression i ? Bodies.GetValue(i, ParameterSubstituter.InlineInvocation) : e;

        private static bool IsWrittenAsNull(Expression e) => IsNullConstant(AsBody(e));

        private static bool CanBeNull(Type type) => !type.IsValueType || Nullable.GetUnderlyingType(type) != null;

        private static Type WiderOf(Type one, Type other)
            => one.IsAssignableFrom(other) ? one : other.IsAssignableFrom(one) ? other : null;

        private static bool IsWrittenAsPlainValue(Expression e) => TextType(e) is Type type && !CanBeNull(type);

        // Inlining an invoked lambda can expose a null, which has no type. The binding checks see only null constants.
        private static bool IsTextOfAnotherType(Expression e) => TextType(e) != e.Type || (e is InvocationExpression && IsWrittenAsNull(e));

        // On a receiver that C# reads as another type, declines a member that another could hide, and an indexer that has a rival.
        // Beside an interface's member, a class can declare or inherit a public one of the same name.
        private static bool FindsMember(Expression receiver, MemberInfo member)
        {
            var type = TextType(receiver);
            var declaring = member.DeclaringType;
            if (!HasMembersOf(receiver, declaring)) return false;
            if (!IsTextOfAnotherType(receiver)) return true;
            if (declaring.IsInterface && !type.IsInterface) return false;
            var nearer = declaring.IsInterface
                ? type.GetInterfaces().Append(type).Where(t => t != declaring && declaring.IsAssignableFrom(t))
                : BaseTypes(type).Prepend(type).TakeWhile(t => t != declaring);
            return !nearer.SelectMany(t => t.GetMembers(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly))
                .Any(m => (m.Name == member.Name || (IsIndexer(m) && IsIndexer(member))) && !Overrides(m, member));
        }

        private static bool IsIndexer(MemberInfo member) => member is PropertyInfo p && p.GetIndexParameters().Length > 0;

        private static bool Overrides(MemberInfo member, MemberInfo other)
            => member is PropertyInfo p && other is PropertyInfo q && p.GetMethod != null && q.GetMethod != null
            && IsSameMethod(p.GetMethod.GetBaseDefinition(), q.GetMethod.GetBaseDefinition());

        // C# can read a receiver as a variant of the interface in the tree, such as IEnumerable<string> for IEnumerable<object>:
        // the same members, with other types.
        private static bool HasMembersOf(Expression receiver, Type declaring)
            => TextType(receiver) is Type type
            && (type == declaring || declaring == typeof(object) || BaseTypes(type).Contains(declaring) || type.GetInterfaces().Contains(declaring));

        private static bool IsComputedInInt(Expression e) => AsText(e).InInt;

        private static bool FindIsComputedInInt(Expression e)
        {
            switch (AsBody(e))
            {
                case ConditionalExpression c: return IsComputedInInt(c.IfTrue) || IsComputedInInt(c.IfFalse);
                case UnaryExpression u when u.NodeType == ExpressionType.Negate || u.NodeType == ExpressionType.UnaryPlus || u.NodeType == ExpressionType.OnesComplement:
                    return u.Method == null && IsSmallInteger(u.Type);
                default: return false;
            }
        }

        private static bool IsSmallInteger(Type type)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            return type == typeof(byte) || type == typeof(sbyte) || type == typeof(short) || type == typeof(ushort);
        }

        // Gives arguments their printed types. The binding checks handle constants and lambdas directly.
        private static Expression[] AsWritten(IEnumerable<Expression> arguments)
            => arguments.Select(AsBody).Select(a => !(a is ConstantExpression) && !IsUntypedLambda(a) && TextType(a) is Type type && type != a.Type
                ? Expression.Parameter(type) : a).ToArray();

        // Declines a generic call if an argument changes type as printed and the corresponding parameter type contains a generic
        // parameter. A lambda, or a null written directly, passes.
        private static bool InfersFromTheTreesTypes(MethodCallExpression node)
            => !node.Method.IsGenericMethod
            || node.Method.GetGenericMethodDefinition().GetParameters()
                .Zip(node.Arguments, (p, a) => !p.ParameterType.ContainsGenericParameters || IsUntypedLambda(a) || !IsTextOfAnotherType(a)).All(same => same);

        private static bool KeepsItsOperands(BinaryExpression node)
        {
            if (node.NodeType == ExpressionType.Coalesce) return TextType(node) != null;

            // Printing a literal can change reference identity.
            if (node.Method == null && !node.Left.Type.IsValueType && (node.NodeType == ExpressionType.Equal || node.NodeType == ExpressionType.NotEqual))
                return IsNullConstant(node.Left) || IsNullConstant(node.Right) || (!IsTextOfAnotherType(node.Left) && !IsTextOfAnotherType(node.Right));

            // C# reads null * null, and null << 1, as an int?.
            if (IsWrittenAsNull(node.Left) && ArithmeticNodeTypes.Contains(node.NodeType)
                && (IsWrittenAsNull(node.Right) || node.NodeType == ExpressionType.LeftShift || node.NodeType == ExpressionType.RightShift)) return false;

            // A null string joined to an object that holds a number would be written as null + 2, a nullable number in C#.
            if (node.Method?.DeclaringType == typeof(string)
                && ((IsWrittenAsNull(node.Left) && TextType(node.Right)?.IsValueType != false) || (IsWrittenAsNull(node.Right) && TextType(node.Left)?.IsValueType != false)))
                return false;

            // The operator checks look at constants themselves.
            return node.Method == null
                || ((node.Left is ConstantExpression || !IsTextOfAnotherType(node.Left)) && (node.Right is ConstantExpression || !IsTextOfAnotherType(node.Right)));
        }

        // The tree can box a short where C# would box an int. A cast of a literal can succeed where unboxing the object would throw.
        private static bool KeepsItsOperand(UnaryExpression node)
        {
            // The tree stores a lifted short negation in a short?. C# keeps an int?.
            if (IsComputedInInt(node) && CanBeNull(node.Type)) return false;

            // The tree narrows a complement, so ~ of the byte 7 is 248. C# keeps the int, -8.
            if (node.NodeType == ExpressionType.OnesComplement && (node.Type == typeof(byte) || node.Type == typeof(ushort))) return false;

            // The tree does nothing to convert a negated short to a short; C# would narrow its int.
            if (node.NodeType == ExpressionType.Convert && node.Type == node.Operand.Type && IsComputedInInt(node.Operand)) return false;
            if (node.NodeType != ExpressionType.Convert || !IsTextOfAnotherType(node.Operand)) return true;
            var written = TextType(node.Operand);
            if (written == null) return false;

            // C# would look for a user-defined conversion from the type as written.
            if (node.Method != null) return node.Operand is ConstantExpression;
            if (node.Operand.Type.IsValueType) return node.Type.IsValueType || written == Nullable.GetUnderlyingType(node.Operand.Type);
            return (Nullable.GetUnderlyingType(node.Type) ?? node.Type).IsAssignableFrom(written);
        }

        private static readonly MethodInfo IsZeroedMethod = typeof(ConvertToCSharp).GetMethod(nameof(IsZeroed), BindingFlags.NonPublic | BindingFlags.Static);

        // Checks every byte of a struct's value. False for one that holds references: the garbage collector can change a
        // reference while its bytes are read, and reflection does not show all that a struct can store.
        private static bool HoldsOnlyZeros(object value) => (bool)IsZeroedMethod.MakeGenericMethod(value.GetType()).Invoke(null, new[] { value });

        private static bool IsZeroed<T>(T value)
            => !System.Runtime.CompilerServices.RuntimeHelpers.IsReferenceOrContainsReferences<T>()
            && System.Runtime.InteropServices.MemoryMarshal.CreateReadOnlySpan(
                ref System.Runtime.CompilerServices.Unsafe.As<T, byte>(ref value), System.Runtime.CompilerServices.Unsafe.SizeOf<T>()).IndexOfAnyExcept((byte)0) < 0;

        // Fork issue #155. An operator node is written as its C# token, and C# then picks the operator method by its own
        // rules. When the node's Method is not the one C# would pick, the node is written as a call to a name that does
        // not exist instead, so that columnar code fails to compile and the query falls back to row mode, reported.
        internal const string DeclinedOperatorPrefix = "__trill_declined_operator__";

        private static readonly Dictionary<ExpressionType, string> BinaryOperatorMethodNames = new Dictionary<ExpressionType, string>
        {
            { ExpressionType.Add, "op_Addition" },
            { ExpressionType.Subtract, "op_Subtraction" },
            { ExpressionType.Multiply, "op_Multiply" },
            { ExpressionType.Divide, "op_Division" },
            { ExpressionType.Modulo, "op_Modulus" },
            { ExpressionType.And, "op_BitwiseAnd" },
            { ExpressionType.Or, "op_BitwiseOr" },
            { ExpressionType.ExclusiveOr, "op_ExclusiveOr" },
            { ExpressionType.LeftShift, "op_LeftShift" },
            { ExpressionType.RightShift, "op_RightShift" },
            { ExpressionType.Equal, "op_Equality" },
            { ExpressionType.NotEqual, "op_Inequality" },
            { ExpressionType.GreaterThan, "op_GreaterThan" },
            { ExpressionType.GreaterThanOrEqual, "op_GreaterThanOrEqual" },
            { ExpressionType.LessThan, "op_LessThan" },
            { ExpressionType.LessThanOrEqual, "op_LessThanOrEqual" },
            { ExpressionType.AndAlso, "op_BitwiseAnd" },
            { ExpressionType.OrElse, "op_BitwiseOr" },
        };

        private static readonly Dictionary<ExpressionType, string> UnaryOperatorMethodNames = new Dictionary<ExpressionType, string>
        {
            { ExpressionType.Negate, "op_UnaryNegation" },
            { ExpressionType.UnaryPlus, "op_UnaryPlus" },
            { ExpressionType.Not, "op_LogicalNot" },
            { ExpressionType.OnesComplement, "op_OnesComplement" },
        };

        // Node types this visitor cannot write faithfully: the checked forms are written unchecked, TypeAs and ArrayLength
        // as their bare operand, Increment and Decrement as unary + and -, the postfix assignments as prefix ones, and
        // NewArrayBounds (new T[n]) as an array holding its bounds.
        private static readonly HashSet<ExpressionType> DeclinedNodeTypes = new HashSet<ExpressionType>
        {
            ExpressionType.NewArrayBounds,
            ExpressionType.AddChecked,
            ExpressionType.SubtractChecked,
            ExpressionType.MultiplyChecked,
            ExpressionType.NegateChecked,
            ExpressionType.ConvertChecked,
            ExpressionType.TypeAs,
            ExpressionType.ArrayLength,
            ExpressionType.Increment,
            ExpressionType.Decrement,
            ExpressionType.AddAssignChecked,
            ExpressionType.SubtractAssignChecked,
            ExpressionType.MultiplyAssignChecked,
            ExpressionType.PostIncrementAssign,
            ExpressionType.PostDecrementAssign,
        };

        // C# writes a comparison of nullable operands as a bool; a node lifted to null gives null when an operand is null.
        private static readonly HashSet<ExpressionType> ComparisonNodeTypes = new HashSet<ExpressionType>
        {
            ExpressionType.Equal,
            ExpressionType.NotEqual,
            ExpressionType.GreaterThan,
            ExpressionType.GreaterThanOrEqual,
            ExpressionType.LessThan,
            ExpressionType.LessThanOrEqual,
        };

        // C# computes these on byte, sbyte, short and ushort in int; a binary node of such a type keeps its own width, as
        // F#'s int16 + int16 does, which wraps at 16 bits. (A plain negation of such a type does not wrap in row mode either,
        // so it agrees with C#; a lifted one does. The expression API defines none of these on char.)
        private static readonly HashSet<ExpressionType> ArithmeticNodeTypes = new HashSet<ExpressionType>
        {
            ExpressionType.Add,
            ExpressionType.Subtract,
            ExpressionType.Multiply,
            ExpressionType.Divide,
            ExpressionType.Modulo,
            ExpressionType.And,
            ExpressionType.Or,
            ExpressionType.ExclusiveOr,
            ExpressionType.LeftShift,
            ExpressionType.RightShift,
        };

        private static Type OperandType(Type type, bool lifted) => lifted ? Nullable.GetUnderlyingType(type) ?? type : type;

        private static bool IsNarrowArithmetic(Expression node)
        {
            if (!ArithmeticNodeTypes.Contains(node.NodeType)) return false;
            var type = Nullable.GetUnderlyingType(node.Type) ?? node.Type;
            return type == typeof(byte) || type == typeof(sbyte) || type == typeof(short) || type == typeof(ushort);
        }

        // Whether the type, or a type it derives from, declares a special-name operator method of this name.
        private static bool DeclaresOperator(Type type, string name)
            => type.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy).Any(m => m.IsSpecialName && m.Name == name);

        // F#'s = and <> are FSharp.Core's generic Operators.op_Equality and op_Inequality. On two operands of one string,
        // enum or primitive type they mean what C#'s == and != mean.
        private static bool IsFSharpEqualityOnCSharpType(BinaryExpression node)
        {
            var method = node.Method;
            var name = node.NodeType == ExpressionType.Equal ? "op_Equality" : node.NodeType == ExpressionType.NotEqual ? "op_Inequality" : null;
            if (name == null || method.Name != name) return false;
            if (method.DeclaringType?.FullName != "Microsoft.FSharp.Core.Operators") return false;
            var type = node.Left.Type;
            return type == node.Right.Type && (type == typeof(string) || type.IsEnum || type.IsPrimitive);
        }

        /// <summary>
        /// Whether C#, given the constructor call this visitor writes for <paramref name="node"/>, picks the node's
        /// constructor: true when the arguments, as written, have exactly its parameter types and no other constructor
        /// takes those types, or when C# could apply no other constructor to them, with optional or params parameters
        /// counted. For an anonymous type C#
        /// infers the member types from the arguments, so they must have exactly its parameter types. A constructor with
        /// a by-reference parameter is declined, since the writer writes its arguments with no modifier.
        /// </summary>
        internal static bool IsConstructorCSharpBinds(NewExpression node)
            => node.Constructor == null
            || (IsConstructorCSharpBinds(node.Constructor, node.Arguments) && IsConstructorCSharpBinds(node.Constructor, AsWritten(node.Arguments)));

        private static bool IsConstructorCSharpBinds(ConstructorInfo constructor, IReadOnlyList<Expression> arguments)
        {
            var parameters = constructor.GetParameters().Select(p => p.ParameterType).ToArray();

            // The writer writes a constructor's arguments with no modifier, so C# cannot bind a by-reference parameter.
            if (parameters.Any(t => t.IsByRef)) return false;
            var exact = Enumerable.Range(0, parameters.Length).All(i => !IsUntypedLambda(arguments[i]) && WrittenType(arguments[i]) == parameters[i]);
            if (constructor.DeclaringType.IsAnonymousType()) return exact;
            foreach (var other in constructor.DeclaringType.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (other.MetadataToken == constructor.MetadataToken) continue;
                var others = other.GetParameters();
                if (exact ? others.Select(p => p.ParameterType).SequenceEqual(parameters) : AcceptsAll(others, arguments)) return false;
            }

            return true;
        }

        /// <summary>
        /// Whether C#, given the call this visitor writes for <paramref name="node"/> (Type.Method(arguments) or
        /// receiver.Method(arguments)), picks the node's method, by the constructor rule: true when the arguments, as
        /// written, have exactly its parameter types and no other method of that name takes those types, or when C# could
        /// apply no other method of that name to them, with optional or params parameters counted, and a generic one's
        /// parameters matched by shape. C# and F# pass an
        /// argument to a parameter of a base type without a cast. A by-reference argument is written with ref, so a call
        /// with an out or in parameter is declined, except Trill's own by-reference comparisons.
        /// Exact arguments are not enough when another method of that name that C# could apply is declared in a type
        /// derived from the one declaring the node's method, since C# then keeps only the derived type's methods; and
        /// an interface method whose implementation on the receiver's type is explicit is declined, since C# cannot
        /// call that implementation by name.
        /// </summary>
        internal static bool IsMethodCSharpBinds(MethodCallExpression node)
            => IsMethodCSharpBinds(node.Method, node.Object?.Type, node.Arguments)
            && (node.Object == null || (!IsComputedInInt(node.Object) && HasMembersOf(node.Object, node.Method.DeclaringType)))
            && InfersFromTheTreesTypes(node)
            && IsMethodCSharpBinds(node.Method, node.Object == null ? null : TextType(node.Object) ?? node.Object.Type, AsWritten(node.Arguments));

        private static bool IsMethodCSharpBinds(MethodInfo method, Type receiver, IReadOnlyList<Expression> arguments)
        {
            var parameters = method.GetParameters().Select(p => p.ParameterType).ToArray();
            if (parameters.Any(t => t.IsByRef))
            {
                // Trill's own by-reference comparisons take their in arguments with no keyword (VisitMethodCall).
                if (ExpressionExtensions.IsComparisonByReference(method)) return true;

                // Every other by-reference argument is written with ref, which does not match an out or in parameter.
                if (method.GetParameters().Any(p => p.IsOut || p.IsIn)) return false;
            }

            var exact = Enumerable.Range(0, parameters.Length).All(i => !IsUntypedLambda(arguments[i]) && WrittenType(arguments[i]) == ElementOf(parameters[i]));
            var owner = method.IsStatic ? method.DeclaringType : receiver;
            var flags = BindingFlags.Public | BindingFlags.NonPublic | (method.IsStatic ? BindingFlags.Static : BindingFlags.Instance);
            var self = method.IsGenericMethod ? method.GetGenericMethodDefinition() : method;
            var same = new List<MethodInfo> { self, self.GetBaseDefinition() };
            var level = self.GetBaseDefinition().DeclaringType;

            // A method that implements the called interface method is the method C# would call, if C# can name it.
            if (!method.IsStatic && method.DeclaringType.IsInterface && method.DeclaringType.IsAssignableFrom(owner) && !owner.IsInterface)
            {
                var map = owner.GetInterfaceMap(method.DeclaringType);
                var at = Array.FindIndex(map.InterfaceMethods, m => m.MetadataToken == method.MetadataToken && m.Module == method.Module);
                if (at >= 0)
                {
                    var target = map.TargetMethods[at];
                    if (target.Name != method.Name) return false;
                    same.Add(target);
                    level = target.GetBaseDefinition().DeclaringType;
                }
            }

            // C# looks a name up on an interface receiver in the interfaces it inherits too, except those the called
            // method's interface derives from: their methods are hidden by it or, being less derived, dropped.
            var candidates = owner.IsInterface
                ? new[] { owner }.Concat(owner.GetInterfaces()).Where(t => t == level || !t.IsAssignableFrom(level)).SelectMany(t => t.GetMethods(flags))
                : owner.GetMethods(flags);
            // An indexer is written with no name, and a class can give its own accessors another one.
            var isIndexer = method.IsSpecialName && method.Name == "get_Item";
            bool IsRival(MethodInfo other) => other.Name == method.Name
                || (isIndexer && other.IsSpecialName && other.Name.StartsWith("get_", StringComparison.Ordinal) && other.GetParameters().Length > 0);
            foreach (var other in candidates)
            {
                if (!IsRival(other) || same.Any(s => IsSameMethod(other, s)) || IsSameMethod(other.GetBaseDefinition(), self.GetBaseDefinition())) continue;
                var others = other.GetParameters();
                if (exact ? others.Select(p => p.ParameterType).SequenceEqual(parameters) || (IsDerivedLevel(other, level) && AcceptsAll(others, arguments))
                    : AcceptsAll(others, arguments)) return false;
            }

            return true;
        }

        // Whether C# counts the method as declared in a type derived from the given one: an override counts where the
        // method it overrides was first declared.
        private static bool IsDerivedLevel(MethodInfo method, Type level)
        {
            var declared = method.GetBaseDefinition().DeclaringType;
            return declared != level && level.IsAssignableFrom(declared);
        }

        /// <summary>
        /// Whether C#, given the collection initializer this visitor writes for <paramref name="node"/>, binds each
        /// element's Add to the node's: each is checked as the call new T(...).Add(arguments). (An element initializer's
        /// Add is always an instance method; Expression.ElementInit refuses a static one.)
        /// </summary>
        internal static bool IsListInitCSharpBinds(ListInitExpression node)
            => node.Initializers.All(i => IsMethodCSharpBinds(Expression.Call(node.NewExpression, i.AddMethod, i.Arguments)));

        private static bool IsSameMethod(MethodInfo a, MethodInfo b) => a.MetadataToken == b.MetadataToken && a.Module == b.Module;

        // Whether C# could apply a method or constructor with these parameters to the arguments as written: in its normal
        // form, any parameters past the arguments being optional or a params array, or in its expanded form, the
        // arguments past the fixed parameters fitting the params array's element type.
        private static bool AcceptsAll(ParameterInfo[] parameters, IReadOnlyList<Expression> arguments)
        {
            var n = arguments.Count;
            if (n <= parameters.Length && Enumerable.Range(0, n).All(i => Fits(parameters[i].ParameterType, arguments[i]))
                && parameters.Skip(n).All(p => p.IsOptional || IsParamArray(p))) return true;
            var last = parameters.Length - 1;
            return last >= 0 && IsParamArray(parameters[last]) && n >= last
                && Enumerable.Range(0, last).All(i => Fits(parameters[i].ParameterType, arguments[i]))
                && Enumerable.Range(last, n - last).All(i => Fits(parameters[last].ParameterType.GetElementType(), arguments[i]));
        }

        // Accepts, for a parameter that may hold a generic method's type parameters: such a parameter fits an argument
        // whose type, or a base type or interface of it, has the parameter's shape, a type parameter fitting any type. A
        // by-reference parameter is counted, conservatively, as taking any argument its element type accepts: an in
        // parameter takes one through a temporary.
        private static bool Fits(Type parameter, Expression argument)
            => IsUntypedLambda(argument) ? LambdaFits(parameter, argument)
                : parameter.IsByRef && !parameter.ContainsGenericParameters ? Accepts(parameter.GetElementType(), argument)
                : parameter.ContainsGenericParameters ? Unifies(parameter, WrittenType(argument)) : Accepts(parameter, argument);

        private static Type ElementOf(Type type) => type.IsByRef ? type.GetElementType() : type;

        // A lambda argument is written without its parameters' types, so C# can convert it to any delegate type (or
        // expression of one) with as many parameters: it is never an exact match, and fits every such parameter.
        private static bool IsUntypedLambda(Expression e)
            => e is LambdaExpression || (e.NodeType == ExpressionType.Quote && ((UnaryExpression)e).Operand is LambdaExpression);

        private static bool LambdaFits(Type parameter, Expression argument)
        {
            var lambda = argument as LambdaExpression ?? (LambdaExpression)((UnaryExpression)argument).Operand;
            if (parameter.IsGenericType && parameter.GetGenericTypeDefinition() == typeof(Expression<>)) parameter = parameter.GetGenericArguments()[0];
            if (parameter.IsGenericParameter) return true;
            if (!typeof(Delegate).IsAssignableFrom(parameter)) return false;
            var invoke = parameter.GetMethod("Invoke");
            return invoke != null && invoke.GetParameters().Length == lambda.Parameters.Count;
        }

        // Counted conservatively: a null argument, and a parameter shape this does not take apart, fit.
        private static bool Unifies(Type parameter, Type argument)
        {
            if (parameter.IsGenericParameter || argument == null) return true;
            if (!parameter.ContainsGenericParameters) return parameter.IsAssignableFrom(argument);
            if (parameter.IsArray) return argument.IsArray && Unifies(parameter.GetElementType(), argument.GetElementType());
            if (!parameter.IsGenericType) return true;
            var definition = parameter.GetGenericTypeDefinition();
            return new[] { argument }.Concat(argument.GetInterfaces()).Concat(BaseTypes(argument))
                .Any(t => t.IsGenericType && t.GetGenericTypeDefinition() == definition
                    && parameter.GetGenericArguments().Zip(t.GetGenericArguments(), Unifies).All(fits => fits));
        }

        private static IEnumerable<Type> BaseTypes(Type type)
        {
            for (var t = type.BaseType; t != null; t = t.BaseType) yield return t;
        }

        private static bool IsParamArray(ParameterInfo parameter) => parameter.IsDefined(typeof(ParamArrayAttribute), false);

        // The type C# gives an argument as this visitor writes it: a constant is written as a literal of its value's
        // type, and a null constant as a null with no type (here, null).
        private static Type WrittenType(Expression argument) => argument is ConstantExpression c ? c.Value?.GetType() : argument.Type;

        // Whether C# could pass the argument, as written, to a parameter of this type: by a reference or boxing
        // conversion, as a null to a reference or nullable type, as a constant zero of an integer type to an enum, by a
        // user-defined implicit conversion, or, counted conservatively, by any numeric conversion.
        private static bool Accepts(Type parameter, Expression argument)
        {
            if (IsUntypedLambda(argument)) return LambdaFits(parameter, argument);
            var type = WrittenType(argument);
            if (type == null) return !parameter.IsValueType || Nullable.GetUnderlyingType(parameter) != null;
            if (parameter.IsEnum && IsIntegerZero(argument)) return true;
            return parameter.IsAssignableFrom(type) || (IsNumeric(parameter) && IsNumeric(type)) || HasImplicitConversion(type, parameter);
        }

        // A constant zero of an integer type, sbyte to ulong (an enum's zero counts too, conservatively).
        private static bool IsIntegerZero(Expression e)
            => e is ConstantExpression c && c.Value != null && Type.GetTypeCode(c.Value.GetType()) is var code
                && code >= TypeCode.SByte && code <= TypeCode.UInt64 && Convert.ToDecimal(c.Value, CultureInfo.InvariantCulture) == 0;

        // Whether a user-defined implicit conversion, declared on either type, a base of it or a nullable type's underlying
        // type, takes the one to the other, with a standard conversion before or after it: by reference, boxing or
        // nullable wrapping, or, counted conservatively, by any numeric conversion.
        private static bool HasImplicitConversion(Type from, Type to)
            => new[] { from, to }.SelectMany(t => new[] { t, Nullable.GetUnderlyingType(t) }).Where(t => t != null)
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy))
                .Any(m => m.Name == "op_Implicit" && m.GetParameters().Length == 1 && IsStandardTo(to, m.ReturnType)
                    && IsStandardTo(m.GetParameters()[0].ParameterType, from));

        private static bool IsStandardTo(Type to, Type from) => to.IsAssignableFrom(from) || (IsNumeric(to) && IsNumeric(from));

        private static bool IsNumeric(Type type)
        {
            type = Nullable.GetUnderlyingType(type) ?? type;
            return (type.IsPrimitive && type != typeof(bool)) || type == typeof(decimal);
        }

        /// <summary>
        /// Whether C#, given the token this visitor writes for <paramref name="node"/>, binds the same operator method as
        /// the node, with the same meaning. False for a node with a conversion lambda, which this visitor does not write,
        /// and for a comparison lifted to null. With no method: true, except for == or != between references where an
        /// operand's class has its own operator. With a method: true for C#'s string concatenation, F#'s = and &lt;&gt; on a
        /// C# type, and a special-name operator method of the node's own operator, declared on the left or right
        /// operand's type with exactly the operand types as its parameters.
        /// </summary>
        internal static bool IsOperatorMethodCSharpBinds(BinaryExpression node)
        {
            if (DeclinedNodeTypes.Contains(node.NodeType) || node.Conversion != null) return false;
            if (node.IsLiftedToNull && ComparisonNodeTypes.Contains(node.NodeType)) return false;
            var method = node.Method;
            if (method == null) return !IsReferenceEqualityOnAnOperatorType(node) && !IsNarrowArithmetic(node);
            if (!BinaryOperatorMethodNames.TryGetValue(node.NodeType, out var name)) return false;
            if (node.NodeType == ExpressionType.Add && IsStringConcatenation(node)) return true;
            if (IsFSharpEqualityOnCSharpType(node)) return true;
            if ((IsWrittenAsAnotherType(node.Left) || IsWrittenAsAnotherType(node.Right)) && HasRivalOperator(node, method)) return false;
            if (!method.IsSpecialName || method.Name != name) return false;
            var left = OperandType(node.Left.Type, node.IsLifted);
            var right = OperandType(node.Right.Type, node.IsLifted);
            if (method.DeclaringType != left && method.DeclaringType != right) return false;
            var parameters = method.GetParameters();
            return parameters.Length == 2 && parameters[0].ParameterType == left && parameters[1].ParameterType == right
                && !HasTiedOperator(method, left, right);
        }

        // Whether an operand's type declares another operator of this name with the same parameter types, as a generic
        // type's operators can once closed (one taking T, one taking string, closed over string): C# picks between them.
        private static bool HasTiedOperator(MethodInfo method, Type left, Type right)
            => new[] { left, right }.Distinct().SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
                .Any(m => m.Name == method.Name && !IsSameMethod(m, method) && m.GetParameters().Select(p => p.ParameterType).SequenceEqual(new[] { left, right }));

        // A node with no method compares references; C# binds == and != between references to a class's own operator
        // (string's included), so such a node is declined unless an operand is a null constant, where they agree.
        private static bool IsReferenceEqualityOnAnOperatorType(BinaryExpression node)
        {
            var name = node.NodeType == ExpressionType.Equal ? "op_Equality" : node.NodeType == ExpressionType.NotEqual ? "op_Inequality" : null;
            if (name == null || IsNullConstant(node.Left) || IsNullConstant(node.Right)) return false;
            return (!node.Left.Type.IsValueType && DeclaresOperator(node.Left.Type, name))
                || (!node.Right.Type.IsValueType && DeclaresOperator(node.Right.Type, name));
        }

        private static bool IsNullConstant(Expression e) => e is ConstantExpression c && c.Value == null;

        // A constant is written as a literal of its value's type, and a null as a null with no type, so C# binds an
        // operator on it by the literal's type, not by the constant's declared type.
        private static bool IsWrittenAsAnotherType(Expression e) => e is ConstantExpression c && WrittenType(c) != c.Type;

        // Whether an operand's type declares another operator of the node's method name with two parameters, which C#
        // could pick for an operand written as a literal.
        private static bool HasRivalOperator(BinaryExpression node, MethodInfo method)
            => new[] { OperandType(node.Left.Type, node.IsLifted), OperandType(node.Right.Type, node.IsLifted) }.Distinct()
                .SelectMany(t => t.GetMethods(BindingFlags.Public | BindingFlags.Static))
                .Any(m => m.Name == method.Name && m != method && m.GetParameters().Length == 2);

        // C# writes s + t as String.Concat(string, string), and a string with any other operand as Concat(object, object),
        // unless an operand's type has its own + or converts to string implicitly, which C# would use instead.
        private static bool IsStringConcatenation(BinaryExpression node)
        {
            var method = node.Method;
            if (method.DeclaringType != typeof(string) || method.Name != nameof(string.Concat)) return false;
            if (node.Left.Type != typeof(string) && node.Right.Type != typeof(string)) return false;
            if (DeclaresOperator(node.Left.Type, "op_Addition") || DeclaresOperator(node.Right.Type, "op_Addition")) return false;
            if (HasImplicitConversion(node.Left.Type, typeof(string)) || HasImplicitConversion(node.Right.Type, typeof(string))) return false;
            var parameters = method.GetParameters();
            if (parameters.Length != 2 || parameters[0].ParameterType != parameters[1].ParameterType) return false;
            return parameters[0].ParameterType == typeof(string) || parameters[0].ParameterType == typeof(object);
        }

        /// <summary>
        /// Whether C# binds the same method as <paramref name="node"/> for the token or cast this visitor writes: true for a
        /// node with no method; for a cast, a special-name op_Implicit or op_Explicit whose parameter is the operand's own
        /// type; otherwise a special-name operator method of the node's own operator declared on the operand's type itself.
        /// </summary>
        internal static bool IsOperatorMethodCSharpBinds(UnaryExpression node)
        {
            if (DeclinedNodeTypes.Contains(node.NodeType)) return false;
            var method = node.Method;
            if (method == null) return true;
            var operand = OperandType(node.Operand.Type, node.IsLifted);
            if (node.NodeType == ExpressionType.Convert)
            {
                // A constant is written as its literal, so C# would choose the conversion by the literal's type.
                if (IsWrittenAsAnotherType(node.Operand)) return false;

                // A lifted user conversion is written as a cast to the nullable type, where C# can pick another
                // conversion declared on the nullable types.
                if (node.IsLifted) return false;
                var parameters = method.GetParameters();
                return method.IsSpecialName
                    && (method.Name == "op_Implicit" || method.Name == "op_Explicit")
                    && parameters.Length == 1 && parameters[0].ParameterType == operand;
            }

            if (!UnaryOperatorMethodNames.TryGetValue(node.NodeType, out var name)) return false;
            return method.IsSpecialName && method.Name == name && method.DeclaringType == operand;
        }

        /// <summary>
        /// The name written in place of a declined node: the prefix, then the node type for a node type this visitor
        /// cannot write, the constructor's type and ".ctor" for a constructor call, or else the operator method's
        /// declaring type and name, with every character that cannot appear in a C# identifier replaced by '_'.
        /// </summary>
        internal static string DeclinedNodeName(Expression node)
        {
            var method = (node as BinaryExpression)?.Method ?? (node as UnaryExpression)?.Method ?? (node as MethodCallExpression)?.Method;
            string text;
            if (node is NewExpression n) text = TypeText(n.Constructor.DeclaringType) + ".ctor";
            else if (method == null || DeclinedNodeTypes.Contains(node.NodeType)) text = node.NodeType.ToString();
            else text = TypeText(method.DeclaringType) + "." + method.Name;
            var name = new StringBuilder(DeclinedOperatorPrefix, DeclinedOperatorPrefix.Length + text.Length);
            foreach (var c in text) name.Append(char.IsLetterOrDigit(c) ? c : '_');
            return name.ToString();
        }

        // A type's namespace and name; a generic type's name without its type arguments (List`1), which would make the
        // name long.
        private static string TypeText(Type type)
        {
            if (type == null) return string.Empty;
            if (!type.IsGenericType) return type.FullName ?? type.Name;
            return type.Namespace == null ? type.Name : type.Namespace + "." + type.Name;
        }

        private bool isInDeclinedNode;

        // The member read, or the type converted to: written as a string, it is part of the cache key.
        private static string LeftOutOfItsName(Expression node)
        {
            var member = (node as MemberExpression)?.Member ?? (node as IndexExpression)?.Indexer;
            if (member != null) return member.DeclaringType + ": " + member;
            var isTyped = node.NodeType == ExpressionType.Conditional || (node is UnaryExpression u && u.NodeType == ExpressionType.Convert && u.Method == null);
            return isTyped ? node.Type.ToString() : null;
        }

        // Writes (name(operands), 1 / 0). The name, unbound, makes the compiler's error name the node; the constant
        // division by zero fails compilation even if a lambda parameter of that name binds the call.
        private void WriteDeclined(Expression node, IEnumerable<Expression> operands)
        {
            var wasInDeclinedNode = this.isInDeclinedNode;
            this.isInDeclinedNode = true;
            this.writer.Write("(");
            this.writer.Write(DeclinedNodeName(node));
            this.writer.Write("(");
            if (LeftOutOfItsName(node) is string rest) this.writer.Write(LiteralText(rest) + ", ");
            VisitCommaDelimitedList(operands);
            this.writer.Write("), 1 / 0)");
            this.isInDeclinedNode = wasInDeclinedNode;
        }

        private void Visit(ExpressionType expressionType)
        {
            this.writer.Write(" ");
            switch (expressionType)
            {
                case ExpressionType.Add:
                case ExpressionType.AddChecked:
                    this.writer.Write("+"); break;

                // Summary:
                //     A bitwise or logical AND operation, such as (a & b) in C# and (a And b) in
                //     Visual Basic.
                case ExpressionType.And:
                    this.writer.Write("&"); break;

                // Summary:
                //     A conditional AND operation that evaluates the second operand only if the
                //     first operand evaluates to true. It corresponds to (a && b) in C# and (a
                //     AndAlso b) in Visual Basic.
                case ExpressionType.AndAlso:
                    this.writer.Write("&&"); break;

                // Summary:
                //     A node that represents a null coalescing operation, such as (a ?? b) in C#
                //     or If(a: break; b) in Visual Basic.
                case ExpressionType.Coalesce:
                    this.writer.Write("??"); break;

                // Summary:
                //     A division operation, such as (a / b), for numeric operands.
                case ExpressionType.Divide:
                    this.writer.Write("/"); break;

                // Summary:
                //     A node that represents an equality comparison, such as (a == b) in C# or
                //     (a = b) in Visual Basic.
                case ExpressionType.Equal:
                    this.writer.Write("=="); break;

                // Summary:
                //     A bitwise or logical XOR operation, such as (a ^ b) in C# or (a Xor b) in
                //     Visual Basic.
                case ExpressionType.ExclusiveOr:
                    this.writer.Write("^"); break;

                // Summary:
                //     A "greater than" comparison, such as (a > b).
                case ExpressionType.GreaterThan:
                    this.writer.Write(">"); break;

                // Summary:
                //     A "greater than or equal to" comparison, such as (a >= b).
                case ExpressionType.GreaterThanOrEqual:
                    this.writer.Write(">="); break;

                // Summary:
                //     A bitwise left-shift operation: break; such as (a << b).
                case ExpressionType.LeftShift:
                    this.writer.Write("<<"); break;

                // Summary:
                //     A "less than" comparison: break; such as (a < b).
                case ExpressionType.LessThan:
                    this.writer.Write("<"); break;

                // Summary:
                //     A "less than or equal to" comparison: break; such as (a <= b).
                case ExpressionType.LessThanOrEqual:
                    this.writer.Write("<="); break;

                // Summary:
                //     An arithmetic remainder operation: break; such as (a % b) in C# or (a Mod b) in
                //     Visual Basic.
                case ExpressionType.Modulo:
                    this.writer.Write("%"); break;

                // Summary:
                //     A multiplication operation: break; such as (a * b): break; without overflow checking: break; for
                //     numeric operands.
                case ExpressionType.Multiply:
                case ExpressionType.MultiplyChecked:
                    this.writer.Write("*"); break;

                // Summary:
                //     An arithmetic negation operation: break; such as (-a). The object a should not be
                //     modified in place.
                case ExpressionType.Negate:
                case ExpressionType.NegateChecked:
                    this.writer.Write("-"); break;

                // Summary:
                //     A unary plus operation: break; such as (+a). The result of a predefined unary plus
                //     operation is the value of the operand: break; but user-defined implementations might
                //     have unusual results.
                case ExpressionType.UnaryPlus:
                    this.writer.Write("+"); break;

                // Summary:
                //     A bitwise complement or logical negation operation. In C#: break; it is equivalent
                //     to (~a) for integral types and to (!a) for Boolean values. In Visual Basic: break;
                //     it is equivalent to (Not a). The object a should not be modified in place.
                case ExpressionType.Not:
                    this.writer.Write("!"); break; // BUG

                // Summary:
                //     An inequality comparison: break; such as (a != b) in C# or (a <> b) in Visual Basic.
                case ExpressionType.NotEqual:
                    this.writer.Write("!="); break;

                // Summary:
                //     A bitwise or logical OR operation: break; such as (a | b) in C# or (a Or b) in Visual
                //     Basic.
                case ExpressionType.Or:
                    this.writer.Write("|"); break;

                // Summary:
                //     A short-circuiting conditional OR operation: break; such as (a || b) in C# or (a
                //     OrElse b) in Visual Basic.
                case ExpressionType.OrElse:
                    this.writer.Write("||"); break;

                // Summary:
                //     A bitwise right-shift operation: break; such as (a >> b).
                case ExpressionType.RightShift:
                    this.writer.Write(">>"); break;

                // Summary:
                //     A subtraction operation: break; such as (a - b): break; without overflow checking: break; for
                //     numeric operands.
                case ExpressionType.Subtract:
                case ExpressionType.SubtractChecked:
                    this.writer.Write("-"); break;

                // Summary:
                //     An assignment operation: break; such as (a = b).
                case ExpressionType.Assign:
                    this.writer.Write("="); break;

                // Summary:
                //     A unary decrement operation: break; such as (a - 1) in C# and Visual Basic. The
                //     object a should not be modified in place.
                case ExpressionType.Decrement:
                    this.writer.Write("-"); break;

                // Summary:
                //     A unary increment operation: break; such as (a + 1) in C# and Visual Basic. The
                //     object a should not be modified in place.
                case ExpressionType.Increment:
                    this.writer.Write("+"); break;

                // Summary:
                //     An addition compound assignment operation: break; such as (a += b): break; without overflow
                //     checking: break; for numeric operands.
                case ExpressionType.AddAssign:
                case ExpressionType.AddAssignChecked:
                    this.writer.Write("+="); break;

                // Summary:
                //     A bitwise or logical AND compound assignment operation: break; such as (a &= b)
                //     in C#.
                case ExpressionType.AndAssign:
                    this.writer.Write("&="); break;

                // Summary:
                //     An division compound assignment operation: break; such as (a /= b): break; for numeric
                //     operands.
                case ExpressionType.DivideAssign:
                    this.writer.Write("/="); break;

                // Summary:
                //     A bitwise or logical XOR compound assignment operation: break; such as (a ^= b)
                //     in C#.
                case ExpressionType.ExclusiveOrAssign:
                    this.writer.Write("^="); break;

                // Summary:
                //     A bitwise left-shift compound assignment: break; such as (a <<= b).
                case ExpressionType.LeftShiftAssign:
                    this.writer.Write("<<="); break;

                // Summary:
                //     An arithmetic remainder compound assignment operation: break; such as (a %= b) in
                //     C#.
                case ExpressionType.ModuloAssign:
                    this.writer.Write("%="); break;

                // Summary:
                //     A multiplication compound assignment operation: break; such as (a *= b): break; without
                //     overflow checking: break; for numeric operands.
                case ExpressionType.MultiplyAssign:
                case ExpressionType.MultiplyAssignChecked:
                    this.writer.Write("*="); break;

                // Summary:
                //     A bitwise or logical OR compound assignment: break; such as (a |= b) in C#.
                case ExpressionType.OrAssign:
                    this.writer.Write("|="); break;

                // Summary:
                //     A bitwise right-shift compound assignment operation: break; such as (a >>= b).
                case ExpressionType.RightShiftAssign:
                    this.writer.Write(">>="); break;

                // Summary:
                //     A subtraction compound assignment operation: break; such as (a -= b): break; without overflow
                //     checking: break; for numeric operands.
                case ExpressionType.SubtractAssign:
                case ExpressionType.SubtractAssignChecked:
                    this.writer.Write("-="); break;

                // Summary:
                //     A unary prefix increment: break; such as (++a). The object a should be modified
                //     in place.
                case ExpressionType.PreIncrementAssign:
                    this.writer.Write("++"); break;

                // Summary:
                //     A unary prefix decrement: break; such as (--a). The object a should be modified
                //     in place.
                case ExpressionType.PreDecrementAssign:
                    this.writer.Write("--"); break;

                // Summary:
                //     A unary postfix increment: break; such as (a++). The object a should be modified
                //     in place.
                case ExpressionType.PostIncrementAssign:
                    this.writer.Write("++"); break;

                // Summary:
                //     A unary postfix decrement: break; such as (a--). The object a should be modified
                //     in place.
                case ExpressionType.PostDecrementAssign:
                    this.writer.Write("--"); break;

                // Summary:
                //     A ones complement operation: break; such as (~a) in C#.
                case ExpressionType.OnesComplement:
                    this.writer.Write("~"); break;

                // Summary:
                //     A true condition value.
                case ExpressionType.IsTrue:
                    this.writer.Write("true"); break;

                // Summary:
                //     A false condition value.
                case ExpressionType.IsFalse:
                    this.writer.Write("false"); break;
            }

            this.writer.Write(" ");
        }

        private void VisitCommaDelimitedList(IEnumerable<Expression> es) => VisitDelimitedList(es, ", ");

        private void VisitDelimitedList(IEnumerable<Expression> es, string delimiter)
        {
            var first = true;
            foreach (var e in es)
            {
                if (!first) this.writer.Write(delimiter);
                first = false;
                Visit(e);
            }
        }

        private void WriteDelimitedList(IEnumerable<string> values, string delimiter)
        {
            var first = true;
            foreach (string value in values)
            {
                if (!first) this.writer.Write(delimiter);
                first = false;
                this.writer.Write(value);
            }
        }
    }

    internal sealed class ConvertToCSharpButWithStringParameters : ConvertToCSharp
    {
        private readonly Dictionary<string, string> arguments;

        public ConvertToCSharpButWithStringParameters(TextWriter writer, Dictionary<ParameterExpression, string> arguments)
            : base(writer)
        {
            this.arguments = new Dictionary<string, string>(arguments.Count);
            foreach (var kv in arguments)
                this.arguments.Add(kv.Key.Name, kv.Value);
        }

        protected override Expression VisitParameter(ParameterExpression node)
        {
            if (this.arguments.TryGetValue(node.Name, out string replacement))
                this.writer.Write(replacement);
            else base.VisitParameter(node);

            return null;
        }
    }

    internal sealed class ColumnOriented : ExpressionVisitor
    {
        private struct ParameterInformation
        {
            public Expression ArrayVariable;
            public Expression IndexVariable;
        }

        private Dictionary<Tuple<ParameterExpression, string>, ParameterInformation> parameterTableForDecomposableTypes;
        private Dictionary<ParameterExpression, ParameterInformation> parameterTableForAtomicTypes;
        private Dictionary<ParameterExpression, Expression> nullTests;
        private bool reconstructsValue;

        public struct SubstitutionInformation
        {
            public ColumnarRepresentation columnarRepresentation;
            public string nameForIndexVariable;
            public Type typeOfBatchVariable;
        }

        private ColumnOriented() { }

        /// <summary>
        /// Transforms a row-oriented lambda into a column-oriented lambda.
        /// For each parameter, e, that is referenced in the body of the lambda as
        /// "e.f" (i.e., a field/property dereference for decomposable types or else
        /// just "e" for atomic types like ints), the reference is changed into "b.f.col[i]"
        /// where b is a batch variable, f is a column on the batch that corresponds to the field
        /// f, and i is the index variable for the row in the column.
        /// </summary>
        /// <param name="rowOrientedLambda"></param>
        /// <param name="substitutionInformation"></param>
        /// <returns>Null if the body could not be transformed</returns>
        public static LambdaExpression/*?*/ Transform(LambdaExpression rowOrientedLambda, IDictionary<ParameterExpression, SubstitutionInformation> substitutionInformation)
            => Transform(rowOrientedLambda, substitutionInformation, out _);

        /// <summary>As the overload above, and reports whether the result rebuilds a parameter's value from its columns.</summary>
        public static LambdaExpression/*?*/ Transform(LambdaExpression rowOrientedLambda, IDictionary<ParameterExpression, SubstitutionInformation> substitutionInformation, out bool reconstructsValue)
            => Transform(rowOrientedLambda, substitutionInformation, false, out reconstructsValue);

        /// <summary>
        /// As the overload above. If <paramref name="nullAwareRebuild"/> is true, a rebuilt value of a type that can be
        /// null is null for a row that the batch's nullness vector marks, as the batch indexer returns. The caller must
        /// then define "_nullnessvector_col" as the batch's nullness vector array, as it defines the column arrays.
        /// </summary>
        public static LambdaExpression/*?*/ Transform(LambdaExpression rowOrientedLambda, IDictionary<ParameterExpression, SubstitutionInformation> substitutionInformation, bool nullAwareRebuild, out bool reconstructsValue)
        {
            Contract.Requires(rowOrientedLambda != null);
            Contract.Requires(substitutionInformation != null);
            Contract.Requires(Contract.ForAll(substitutionInformation.Keys, k => rowOrientedLambda.Parameters.Contains(k)));

            var me = new ColumnOriented
            {
                parameterTableForDecomposableTypes = new Dictionary<Tuple<ParameterExpression, string>, ParameterInformation>(),
                parameterTableForAtomicTypes = new Dictionary<ParameterExpression, ParameterInformation>(),
                nullTests = new Dictionary<ParameterExpression, Expression>()
            };
            var parameterMapping = new Dictionary<ParameterExpression, ParameterExpression>();
            var i = 0;

            // Create a mapping for each parameter/field pair, <p,f> to the indexable expression that will be substituted
            // for occurrences of "p.f" in the body of the function.
            // For fields represented as ColumnBatch<T>, this is "b.f.col", i.e., directly to the array contained in the column batch.
            // For fields represented as MultiString, this is "b.f", since generated code uses the MultiString indexer.
            foreach (var kv in substitutionInformation)
            {
                var parameter = kv.Key;
                var si = kv.Value;
                if (!rowOrientedLambda.Parameters.Contains(parameter))
                    throw new InvalidOperationException("Key in dictionary must be a parameter of the lambda!");
                var cr = si.columnarRepresentation;
                var batchName = "b" + (i++).ToString(CultureInfo.InvariantCulture);
                var batchType = si.typeOfBatchVariable;
                var batchVariable = Expression.Variable(batchType, batchName);
                parameterMapping.Add(parameter, batchVariable);
                var indexVariableName = si.nameForIndexVariable;
                var indexExpression = Expression.Variable(typeof(int), indexVariableName);
                if (cr.noFields)
                {
                    var columnarField = cr.PseudoField;
                    var batchField = batchType.GetTypeInfo().GetField(columnarField.Name);
                    var columnBatch = Expression.MakeMemberAccess(batchVariable, batchField);
                    var colArrayOfColumnBatch = Expression.MakeMemberAccess(columnBatch, batchField.FieldType.GetTypeInfo().GetField("col"));
                    me.parameterTableForAtomicTypes.Add(
                        parameter,
                        new ParameterInformation { ArrayVariable = colArrayOfColumnBatch, IndexVariable = indexExpression, });
                }
                else
                {
                    foreach (var f in cr.Fields.Values)
                    {
                        Expression arrayToUse;
                        var batchField = batchType.GetTypeInfo().GetField(f.Name);
                        var batchFieldType = batchField.FieldType;
                        if (batchFieldType.GetTypeInfo().IsGenericType && batchFieldType.GetGenericTypeDefinition().Equals(typeof(ColumnBatch<>)))
                        {
                            // ColumBatch<T> for some T
                            var columnBatch = Expression.MakeMemberAccess(batchVariable, batchField);
                            var colArrayOfColumnBatch = Expression.MakeMemberAccess(columnBatch, batchField.FieldType.GetTypeInfo().GetField("col"));
                            arrayToUse = colArrayOfColumnBatch;
                        }
                        else if (batchFieldType.Equals(typeof(MultiString)))
                        {
                            // MultiString
                            arrayToUse = Expression.MakeMemberAccess(batchVariable, batchField);
                        }
                        else continue; // Possible error? Should this just be silent?
                        me.parameterTableForDecomposableTypes.Add(
                            Tuple.Create(parameter, f.OriginalName),
                            new ParameterInformation { ArrayVariable = arrayToUse, IndexVariable = indexExpression, });
                    }

                    // b._nullnessvector.col[i >> 6] & (1L << (i & 0x3f)), the batch indexer's test; IntroduceArrayVariables
                    // turns the array into _nullnessvector_col.
                    var nullness = batchType.GetTypeInfo().GetField("_nullnessvector");
                    if (nullAwareRebuild && nullness != null && parameter.Type.CanContainNull() && !parameter.Type.IsAnonymousTypeName())
                    {
                        var word = Expression.ArrayAccess(
                            Expression.MakeMemberAccess(Expression.MakeMemberAccess(batchVariable, nullness), nullness.FieldType.GetTypeInfo().GetField("col")),
                            Expression.RightShift(indexExpression, Expression.Constant(6)));
                        var bit = Expression.LeftShift(Expression.Constant(1L), Expression.And(indexExpression, Expression.Constant(0x3f)));
                        me.nullTests.Add(parameter, Expression.NotEqual(Expression.And(word, bit), Expression.Constant(0L)));
                    }
                }
            }
            var transformedBody = me.Visit(rowOrientedLambda.Body);
            var transformedParameters = rowOrientedLambda.Parameters.Select(p => parameterMapping.ContainsKey(p) ? parameterMapping[p] : p).ToArray();
            var transformedLambda = Expression.Lambda(transformedBody, transformedParameters);
            reconstructsValue = me.reconstructsValue;
            return transformedLambda;
        }

        protected override Expression VisitParameter(ParameterExpression node)
        {
            if (this.parameterTableForAtomicTypes.TryGetValue(node, out var parameterInfo))
            {
                var arrayAccess = Expression.ArrayAccess(parameterInfo.ArrayVariable, parameterInfo.IndexVariable);
                return arrayAccess;
            }

            if (this.parameterTableForDecomposableTypes.Keys.Any(k => k.Item1.Equals(node)))
            {
                // Then the parameter was not used as a receiver for a field dereference.
                // In that case, the whole value is needed but its type will have been
                // decomposed into a columnar representation.
                // So its value must be reconstructed from its columnar representation.
                // Flag that this is happening so clients can decide what to do about it.
                this.reconstructsValue = true;
                var rebuilt = ReconstructValue(node);
                return this.nullTests.TryGetValue(node, out var isNull)
                    ? Expression.Condition(isNull, Expression.Constant(null, node.Type), rebuilt)
                    : rebuilt;
            }
            return base.VisitParameter(node);
        }

        private Expression ReconstructValue(ParameterExpression p)
        {
            var t = p.Type;
            var fieldsDictionary = this.parameterTableForDecomposableTypes
                .Where(kv => kv.Key.Item1.Equals(p))
                ;

            if (!t.IsAnonymousTypeName())
            {
                // case: the type t is not anonymous.
                // it must have a nullary ctor and public fields/properties that can be assigned to
                // generate: new T() {f1 = f1_col[i], f2 = f2_col[i], ... fn = fn_col[i] }
                var newExpression = Expression.New(t);
                var memberInitExpression = Expression.MemberInit(
                    newExpression,
                    fieldsDictionary
                    .Select(kv =>
                    {
                        var memberInfo = t.GetTypeInfo().GetField(kv.Key.Item2) as MemberInfo;
                        if (memberInfo == null) memberInfo = t.GetTypeInfo().GetProperty(kv.Key.Item2) as MemberInfo;
                        return Expression.Bind(memberInfo, MakeIndexedAccessExpression(kv.Value));
                    }));
                return memberInitExpression;
            }
            else
            {
                // case: the type t is anonymous.
                // Then t has a constructor that takes n arguments.
                // generate: (T)Activator.CreateInstance(typeof(T), new object[]{f1_col[i], f2_col[i], ..., fn_col[i]})
                var argsToCtor = new List<Expression> { Expression.Constant(t, typeof(Type)) };
                var args = fieldsDictionary
                    .Select(kv => MakeIndexedAccessExpression(kv.Value))
                    .Select(a => Expression.Convert(a, typeof(object)));
                argsToCtor.Add(Expression.NewArrayInit(typeof(object), args.ToArray()));

                var createInstanceCall = Expression.Call(typeof(Activator), "CreateInstance", null, argsToCtor.ToArray());
                var cast = Expression.Convert(createInstanceCall, t);
                return cast;
            }
        }

        /// <summary>
        /// Converts expressions of the form "t.F" to "batch.F'[i]"
        /// when F is a field (of type A) defined in the type T that the user query is written over.
        /// batch is a parameter whose type is the batch class generated from T.
        /// F' is the indexable expression that was computed in the Transform method.
        /// i is the a variable of type int
        /// </summary>
        /// <param name="node"></param>
        /// <returns></returns>
        protected override Expression VisitMember(MemberExpression node)
        {
            var m = node.Member;
            if (node.Expression is ParameterExpression parameter)
            {
                if (this.parameterTableForDecomposableTypes.TryGetValue(Tuple.Create(parameter, m.Name), out var parameterInfo))
                    return MakeIndexedAccessExpression(parameterInfo);
                if (this.parameterTableForAtomicTypes.TryGetValue(parameter, out _))
                    throw new InvalidOperationException();
            }

            return base.VisitMember(node);
        }

        private static Expression MakeIndexedAccessExpression(ParameterInformation pi)
        {
            var a = pi.ArrayVariable;
            var i = pi.IndexVariable;
            if (a.Type.IsArray)
            {
                var arrayAccess = Expression.ArrayAccess(a, i);
                return arrayAccess;
            }
            else if (a.Type.Equals(typeof(MultiString)))
            {
                return Expression.Property(a, "Item", i);
            }
            else throw new InvalidOperationException();
        }
    }

    /// <summary>
    /// Finds whether a lambda can write into storage of its parameter that columnar code maps to a column element:
    /// a column member or a field inside one, or the parameter itself when it is stored in one column.
    /// </summary>
    internal sealed class ColumnWriteFinder : ExpressionVisitor
    {
        private readonly ParameterExpression parameter;
        private readonly HashSet<string> columns; // null when the payload is stored in one column
        private bool found;

        private ColumnWriteFinder(ParameterExpression parameter, HashSet<string> columns)
        {
            this.parameter = parameter;
            this.columns = columns;
        }

        public static bool Find(LambdaExpression function, ColumnarRepresentation representation)
        {
            var parameter = function.Parameters[0];
            var columns = representation.noFields ? null : new HashSet<string>(representation.Fields.Values.Select(f => f.OriginalName));
            var finder = new ColumnWriteFinder(parameter, columns);
            finder.Visit(function.Body);
            return finder.found;
        }

        // A method or getter called on struct storage gets that storage by reference and can change it. It cannot when
        // the struct type is readonly, or when the member is readonly and declared on the struct itself. A member
        // declared elsewhere, such as on an interface or on object, can run the struct's own code, which may write.
        private static bool MayWrite(Type receiver, MethodInfo method)
            => receiver.GetTypeInfo().IsValueType && !IsReadOnly(receiver.GetTypeInfo())
                && !(method.DeclaringType == receiver && IsReadOnly(method));

        private static bool IsReadOnly(MemberInfo member)
            => member.GetCustomAttributesData().Any(a => a.AttributeType.FullName == "System.Runtime.CompilerServices.IsReadOnlyAttribute");

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (node.Object != null && IsColumnStorage(node.Object) && MayWrite(node.Object.Type, node.Method)) this.found = true;
            CheckByRef(node.Method.GetParameters(), node.Arguments);
            return base.VisitMethodCall(node);
        }

        protected override Expression VisitNew(NewExpression node)
        {
            if (node.Constructor != null) CheckByRef(node.Constructor.GetParameters(), node.Arguments);
            return base.VisitNew(node);
        }

        protected override Expression VisitInvocation(InvocationExpression node)
        {
            var invoke = node.Expression.Type.GetTypeInfo().GetMethod("Invoke");
            if (invoke != null) CheckByRef(invoke.GetParameters(), node.Arguments);
            return base.VisitInvocation(node);
        }

        protected override Expression VisitMember(MemberExpression node)
        {
            if (node.Member is PropertyInfo property && node.Expression != null && IsColumnStorage(node.Expression)
                && property.GetMethod != null && MayWrite(node.Expression.Type, property.GetMethod))
            {
                this.found = true;
            }

            return base.VisitMember(node);
        }

        protected override Expression VisitIndex(IndexExpression node)
        {
            if (node.Object != null && IsColumnStorage(node.Object) && node.Indexer?.GetMethod != null && MayWrite(node.Object.Type, node.Indexer.GetMethod))
                this.found = true;
            return base.VisitIndex(node);
        }

        protected override Expression VisitBinary(BinaryExpression node)
        {
            switch (node.NodeType)
            {
                case ExpressionType.Assign:
                case ExpressionType.AddAssign:
                case ExpressionType.AddAssignChecked:
                case ExpressionType.AndAssign:
                case ExpressionType.DivideAssign:
                case ExpressionType.ExclusiveOrAssign:
                case ExpressionType.LeftShiftAssign:
                case ExpressionType.ModuloAssign:
                case ExpressionType.MultiplyAssign:
                case ExpressionType.MultiplyAssignChecked:
                case ExpressionType.OrAssign:
                case ExpressionType.PowerAssign:
                case ExpressionType.RightShiftAssign:
                case ExpressionType.SubtractAssign:
                case ExpressionType.SubtractAssignChecked:
                    if (IsWriteTarget(node.Left)) this.found = true;
                    break;
            }

            return base.VisitBinary(node);
        }

        protected override Expression VisitUnary(UnaryExpression node)
        {
            switch (node.NodeType)
            {
                case ExpressionType.PreIncrementAssign:
                case ExpressionType.PreDecrementAssign:
                case ExpressionType.PostIncrementAssign:
                case ExpressionType.PostDecrementAssign:
                    if (IsWriteTarget(node.Operand)) this.found = true;
                    break;
            }

            return base.VisitUnary(node);
        }

        private void CheckByRef(ParameterInfo[] parameters, ReadOnlyCollection<Expression> arguments)
        {
            for (int i = 0; i < parameters.Length && i < arguments.Count; i++)
            {
                if (parameters[i].ParameterType.IsByRef && IsColumnStorage(arguments[i])) this.found = true;
            }
        }

        // An assignment or increment writes column storage when it targets that storage, or a member of it or an
        // element through its indexer when the storage is a struct.
        private bool IsWriteTarget(Expression e)
        {
            if (IsColumnStorage(e)) return true;
            var receiver = e is MemberExpression member ? member.Expression : (e as IndexExpression)?.Object;
            return receiver != null && receiver.Type.GetTypeInfo().IsValueType && IsColumnStorage(receiver);
        }

        private bool IsColumnStorage(Expression e)
        {
            if (e == this.parameter) return this.columns == null;
            if (!(e is MemberExpression member)) return false;
            if (member.Expression == this.parameter) return this.columns != null && this.columns.Contains(member.Member.Name);
            return member.Member is FieldInfo && member.Expression != null && member.Expression.Type.GetTypeInfo().IsValueType
                && IsColumnStorage(member.Expression);
        }
    }

    internal sealed class IntroduceArrayVariables : ExpressionVisitor
    {
        private IDictionary<ParameterExpression, string> parameterSubstitutionNames;
        private ReadOnlyCollection<ParameterExpression> lambdaParameters;

        private IntroduceArrayVariables() { }

        /// <summary>
        /// Tranforms a lambda's body into a new expression.
        /// The input lambda is of the form (b_1, ..., b_n) => B.
        /// The body, B, has expressions of the form "b_i.f.col[i]".
        /// The new expression replaces such expressions with "x_i_f_col[i]"
        /// where "x_i_f_col" is a newly created (array) variable of the correct type.
        /// It is up to the caller to make sure that variables with the same name are
        /// defined in the scope for which the returned expression is used.
        /// The value of "x" for each parameter b_i is specified in the <paramref name="parameterSubstitutionNames"/>.
        /// If a parameter, b_i, is not a key in the dictionary, then any references to it will be left
        /// unchanged.
        /// </summary>
        /// <param name="inputLambda"></param>
        /// <param name="parameterSubstitutionNames">If provided, used to map parameters of the lambda to the
        /// name to use as the first part of the array variable. If not provided, then all parameters will
        /// be substituted for and the name of the parameter will be used for "x".
        /// </param>
        /// <returns></returns>
        public static LambdaExpression Transform(LambdaExpression inputLambda, IDictionary<ParameterExpression, string> parameterSubstitutionNames = null)
        {
            Contract.Requires(inputLambda != null);
            Contract.Requires(parameterSubstitutionNames == null || Contract.ForAll(parameterSubstitutionNames.Keys, p => inputLambda.Parameters.Contains(p)));

            var me = new IntroduceArrayVariables
            {
                lambdaParameters = inputLambda.Parameters,
                parameterSubstitutionNames = parameterSubstitutionNames
            };
            var transformedBody = me.Visit(inputLambda.Body);
            var newParameters = new List<ParameterExpression>();
            foreach (var p in inputLambda.Parameters)
            {
                if (parameterSubstitutionNames.ContainsKey(p))
                    newParameters.Add(p);
            }
            return Expression.Lambda(transformedBody, newParameters.ToArray());
        }

        protected override Expression VisitIndex(IndexExpression node)
        {
            if (!(node.Object is MemberExpression colFieldAccess)) goto JustVisit;
            var colMember = colFieldAccess.Member as FieldInfo;
            if (colMember == null) goto JustVisit;
            ParameterExpression batchVariable;
            FieldInfo fieldInfo;
            if (colMember.FieldType.IsArray)
            {
                // then the colMember should be "col" in the expression "b.f.col"
                if (!colMember.Name.Equals("col")) goto JustVisit;
                if (!(colFieldAccess.Expression is MemberExpression fieldAccess)) goto JustVisit;
                fieldInfo = fieldAccess.Member as FieldInfo;
                if (fieldInfo == null) goto JustVisit;
                batchVariable = fieldAccess.Expression as ParameterExpression;
                if (batchVariable == null) goto JustVisit;
            }
            else if (colMember.FieldType.Equals(typeof(MultiString)))
            {
                // then the colMember is f in the expression "b.f"
                fieldInfo = colMember;
                batchVariable = colFieldAccess.Expression as ParameterExpression;
                if (batchVariable == null) goto JustVisit;

            }
            else goto JustVisit;

            if (!this.lambdaParameters.Contains(batchVariable)) goto JustVisit; // Could be a nested lambda, so not an error.
            string nameToUse = batchVariable.Name;
            if (this.parameterSubstitutionNames != null)
            {
                if (this.parameterSubstitutionNames.TryGetValue(batchVariable, out string preferredName))
                    nameToUse = preferredName;
                else goto JustVisit;
            }

            // At this point we know the index expression is "b.F.col[i]" or "b.F.Item[i]" (for a MultiString).
            // Create a new variable b_F_col with the right type and return "b_F_col[i]".
            // REVIEW: Should the variables be cached (or created eagerly at the beginning) so at
            // most one gets created for each field F?
            var arrayVariableName = string.Format(CultureInfo.InvariantCulture, "{0}{1}{2}_col", nameToUse, string.IsNullOrWhiteSpace(nameToUse) ? string.Empty : "_", fieldInfo.Name);
            var arrayVariable = Expression.Variable(colMember.FieldType, arrayVariableName);
            if (colMember.FieldType.IsArray)
            {
                // F is a ColumnBatch<T> for some T
                return Expression.ArrayAccess(arrayVariable, node.Arguments.ToArray());
            }
            else
            {
                // F is a MultiString
                return Expression.Property(arrayVariable, "Item", node.Arguments.ToArray());
            }

        JustVisit:
            return base.VisitIndex(node);
        }
    }

    internal sealed class GroupInputAndKeyInliner<TReduceKey, TBind, TOutput> : ExpressionVisitor
    {
        private GroupInputAndKeyInliner() { }

        protected override Expression VisitMember(MemberExpression node)
        {
            if (node.Member.Name == "Key" && node.Expression.NodeType == ExpressionType.New)
            {
                var newExp = (NewExpression)node.Expression;
                if (newExp.Type == typeof(GroupSelectorInput<TReduceKey>)) return newExp.Arguments[0];
            }
            return base.VisitMember(node);
        }

        public static Expression<Func<TReduceKey, TBind, TOutput>> Transform(LambdaExpression input)
            => new GroupInputAndKeyInliner<TReduceKey, TBind, TOutput>().Visit(input) as Expression<Func<TReduceKey, TBind, TOutput>>;
    }

    internal sealed class GroupInputInliner<TReduceKey, TBind, TOutput> : ExpressionVisitor
    {
        private readonly ParameterExpression parameter;
        private readonly ParameterExpression newParameter;

        private GroupInputInliner(ParameterExpression parameter, ParameterExpression newParameter)
        {
            this.parameter = parameter;
            this.newParameter = newParameter;
        }

        protected override Expression VisitMember(MemberExpression node)
            => node.Member.Name == "Key" && node.Expression == this.parameter
                ? this.newParameter
                : base.VisitMember(node);

        protected override Expression VisitParameter(ParameterExpression node)
        {
            if (node == this.parameter) throw new InvalidOperationException("Cannot use a group key outside of accessing its key.");
            return base.VisitParameter(node);
        }

        public static Expression<Func<TReduceKey, TBind, TOutput>> Transform(Expression<Func<GroupSelectorInput<TReduceKey>, TBind, TOutput>> input)
        {
            var newParameter = Expression.Parameter(typeof(TReduceKey), input.Parameters[0].Name);
            var newBody = new GroupInputInliner<TReduceKey, TBind, TOutput>(input.Parameters[0], newParameter).Visit(input.Body);
            return Expression.Lambda<Func<TReduceKey, TBind, TOutput>>(newBody, newParameter, input.Parameters[1]);
        }
    }

    /// <summary>
    /// Finds occurrences of parameter instances that are *not* dereferenced by a field/property
    /// access.
    /// </summary>
    internal sealed class ParameterInstanceFinder : ExpressionVisitor
    {
        private bool foundInstance = false;
        private readonly HashSet<ParameterExpression> parameters;

        private ParameterInstanceFinder(HashSet<ParameterExpression> parameters) => this.parameters = parameters;

        public static bool FoundInstance(LambdaExpression function)
        {
            Contract.Requires(function != null);

            var hashSet = new HashSet<ParameterExpression>(function.Parameters);
            var me = new ParameterInstanceFinder(hashSet);
            me.Visit(function.Body);
            return me.foundInstance;
        }

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (node.Object != null)
            {
                if (node.Object is ParameterExpression p && this.parameters.Contains(p)) this.foundInstance = true;
                Visit(node.Object);
            }
            foreach (var arg in node.Arguments)
            {
                if (arg is ParameterExpression p && this.parameters.Contains(p)) this.foundInstance = true;
                Visit(arg);
            }
            return node;
        }

        protected override Expression VisitBinary(BinaryExpression node)
        {
            if (node.Left is ParameterExpression p && this.parameters.Contains(p)) this.foundInstance = true;
            Visit(node.Left);

            p = node.Right as ParameterExpression;
            if (p != null && this.parameters.Contains(p)) this.foundInstance = true;
            Visit(node.Right);

            return node;
        }

        protected override Expression VisitUnary(UnaryExpression node)
        {
            if (node.Operand is ParameterExpression p && this.parameters.Contains(p)) this.foundInstance = true;
            Visit(node.Operand);

            return node;
        }

        protected override Expression VisitConditional(ConditionalExpression node)
        {
            if (node.Test is ParameterExpression p && this.parameters.Contains(p)) this.foundInstance = true;
            Visit(node.Test);

            p = node.IfTrue as ParameterExpression;
            if (p != null && this.parameters.Contains(p)) this.foundInstance = true;
            Visit(node.IfTrue);

            p = node.IfFalse as ParameterExpression;
            if (p != null && this.parameters.Contains(p)) this.foundInstance = true;
            Visit(node.IfFalse);

            return node;
        }
    }
}