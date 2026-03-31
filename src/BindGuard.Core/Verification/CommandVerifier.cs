using System.Reflection;

namespace BindGuard.Verification;

/// <summary>コマンドバインディングの検証</summary>
public class CommandVerifier
{
    private const string CommandSuffix = "Command";

    /// <summary>VMにコマンドプロパティが存在するか検証</summary>
    public VerificationResult VerifyCommand(Type viewModelType, string commandPath)
    {
        // 1. ICommand型のプロパティを直接探す
        var prop = viewModelType.GetProperty(commandPath, BindingFlags.Public | BindingFlags.Instance);
        if (prop is not null)
        {
            if (!ImplementsICommand(prop.PropertyType))
            {
                return new VerificationResult
                {
                    PropertyPath = commandPath,
                    IsValid = false,
                    ErrorMessage = $"Property '{commandPath}' on type '{viewModelType.Name}' does not implement ICommand",
                };
            }

            return new VerificationResult
            {
                PropertyPath = commandPath,
                IsValid = true,
            };
        }

        // 2. [RelayCommand] パターンを逆引き
        if (commandPath.EndsWith(CommandSuffix, StringComparison.Ordinal))
        {
            var methodBase = commandPath[..^CommandSuffix.Length];
            if (HasRelayCommandMethod(viewModelType, methodBase))
            {
                return new VerificationResult
                {
                    PropertyPath = commandPath,
                    IsValid = true,
                };
            }
        }

        return new VerificationResult
        {
            PropertyPath = commandPath,
            IsValid = false,
            ErrorMessage = $"Command '{commandPath}' not found on type '{viewModelType.Name}' (no matching property or [RelayCommand] method)",
        };
    }

    /// <summary>メソッド名 or メソッド名+Async に [RelayCommand] があるか確認</summary>
    private static bool HasRelayCommandMethod(Type type, string methodBase)
    {
        var candidates = new[] { methodBase, methodBase + "Async" };
        var methods = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

        foreach (var method in methods)
        {
            if (!candidates.Contains(method.Name, StringComparer.Ordinal)) continue;

            if (method.GetCustomAttributes(true).Any(attr =>
                attr.GetType().Name is "RelayCommandAttribute" or "RelayCommand"))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>ICommandの実装チェック（名前ベースでWPFハード依存を回避）</summary>
    private static bool ImplementsICommand(Type type)
    {
        return type.GetInterfaces().Any(i =>
            i.Name == "ICommand" &&
            (i.Namespace == "System.Windows.Input" || i.FullName == "System.Windows.Input.ICommand"));
    }
}
