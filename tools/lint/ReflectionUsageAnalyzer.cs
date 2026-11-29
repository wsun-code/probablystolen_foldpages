using System;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;

namespace FoldPages.Lint
{
    /// <summary>
    /// 构建期门禁，把 Reflect.cs 顶部的约定变成错误：
    ///   FPL001 反射只许出现在 src/Reflect.cs；
    ///   FPL002 反射目标必须是 typeof(...) 字面量；
    ///   FPL003 typeof 的类型必须由 Assembly-CSharp 声明。
    /// 静态分析看不到 dynamic、字符串拼装等运行期路径，也不判断“只读 vs 窄写”的意图。
    /// </summary>
    [DiagnosticAnalyzer(LanguageNames.CSharp)]
    public sealed class ReflectionUsageAnalyzer : DiagnosticAnalyzer
    {
        private const string BoundaryFile = "Reflect.cs";
        private const string GameAssembly = "Assembly-CSharp";

        private static readonly DiagnosticDescriptor OutsideBoundary = new DiagnosticDescriptor(
            "FPL001",
            "reflection outside the boundary file",
            "'{0}' is reflection and must be called from src/Reflect.cs",
            "FoldPages.Reflection",
            DiagnosticSeverity.Error,
            true);

        private static readonly DiagnosticDescriptor LiteralTarget = new DiagnosticDescriptor(
            "FPL002",
            "reflection target must be a typeof literal",
            "'{0}' must target typeof(...), not a computed type",
            "FoldPages.Reflection",
            DiagnosticSeverity.Error,
            true);

        private static readonly DiagnosticDescriptor GameTarget = new DiagnosticDescriptor(
            "FPL003",
            "reflection target must be a game type",
            "'{0}' targets '{1}', which is not declared in Assembly-CSharp",
            "FoldPages.Reflection",
            DiagnosticSeverity.Error,
            true);

        private static readonly ImmutableHashSet<string> TypeGetters = ImmutableHashSet.Create(
            StringComparer.Ordinal,
            "GetField", "GetFields", "GetProperty", "GetProperties", "GetMethod", "GetMethods",
            "GetMember", "GetMembers", "GetConstructor", "GetConstructors", "GetEvent", "GetEvents",
            "GetNestedType", "GetNestedTypes", "InvokeMember");

        public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics =>
            ImmutableArray.Create(OutsideBoundary, LiteralTarget, GameTarget);

        public override void Initialize(AnalysisContext context)
        {
            context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
            context.EnableConcurrentExecution();
            context.RegisterSyntaxNodeAction(AnalyzeInvocation, SyntaxKind.InvocationExpression);
            context.RegisterSyntaxNodeAction(AnalyzeUsingDirective, SyntaxKind.UsingDirective);
        }

        private static void AnalyzeUsingDirective(SyntaxNodeAnalysisContext context)
        {
            var directive = (UsingDirectiveSyntax)context.Node;
            string name = directive.Name?.ToString();
            if (name == null || name != "System.Reflection")
            {
                return;
            }

            if (IsBoundary(context.Node.SyntaxTree))
            {
                return;
            }

            context.ReportDiagnostic(Diagnostic.Create(OutsideBoundary, directive.GetLocation(), "using " + name));
        }

        private static void AnalyzeInvocation(SyntaxNodeAnalysisContext context)
        {
            var invocation = (InvocationExpressionSyntax)context.Node;
            if (!(context.SemanticModel.GetSymbolInfo(invocation).Symbol is IMethodSymbol method))
            {
                return;
            }

            ExpressionSyntax target = null;
            bool typedTarget = false;

            if (IsAccessTools(method))
            {
                var arguments = invocation.ArgumentList.Arguments;
                if (arguments.Count == 0)
                {
                    return;
                }

                target = arguments[0].Expression;
                typedTarget = true;
            }
            else if (method.ContainingType?.ToDisplayString() == "System.Type"
                && TypeGetters.Contains(method.Name))
            {
                target = (invocation.Expression as MemberAccessExpressionSyntax)?.Expression;
                typedTarget = true;
            }
            else if (!IsSystemReflection(method) && !IsHarmonyTraverse(method))
            {
                return;
            }

            if (!IsBoundary(context.Node.SyntaxTree))
            {
                context.ReportDiagnostic(Diagnostic.Create(OutsideBoundary, invocation.GetLocation(), method.ToDisplayString()));
                return;
            }

            if (!typedTarget || target == null)
            {
                return;
            }

            if (!(target is TypeOfExpressionSyntax typeOf))
            {
                context.ReportDiagnostic(Diagnostic.Create(LiteralTarget, target.GetLocation(), method.ToDisplayString()));
                return;
            }

            ITypeSymbol reflected = context.SemanticModel.GetTypeInfo(typeOf.Type).Type;
            if (reflected?.ContainingAssembly?.Name != GameAssembly)
            {
                context.ReportDiagnostic(Diagnostic.Create(
                    GameTarget,
                    typeOf.Type.GetLocation(),
                    method.ToDisplayString(),
                    reflected?.ToDisplayString() ?? typeOf.Type.ToString()));
            }
        }

        private static bool IsBoundary(SyntaxTree tree)
        {
            return string.Equals(
                System.IO.Path.GetFileName(tree.FilePath),
                BoundaryFile,
                StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsAccessTools(IMethodSymbol method)
        {
            return method.ContainingType?.Name == "AccessTools"
                && method.ContainingType.ContainingNamespace?.ToDisplayString() == "HarmonyLib";
        }

        private static bool IsHarmonyTraverse(IMethodSymbol method)
        {
            return method.ContainingType?.Name == "Traverse"
                && method.ContainingType.ContainingNamespace?.ToDisplayString() == "HarmonyLib";
        }

        private static bool IsSystemReflection(IMethodSymbol method)
        {
            string ns = method.ContainingNamespace?.ToDisplayString();
            return ns != null
                && (ns == "System.Reflection" || ns.StartsWith("System.Reflection.", StringComparison.Ordinal));
        }
    }
}
