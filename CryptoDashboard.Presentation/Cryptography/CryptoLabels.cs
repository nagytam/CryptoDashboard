using CryptoDashboard.Domain.Cryptography;
using static CryptoDashboard.Localization.Loc;

namespace CryptoDashboard.Presentation.Cryptography;

/// <summary>The translated labels and the badge colours of the cryptographic algorithm pages.</summary>
public static class CryptoLabels
{
    public static string StatusClass(CryptoStatus status) => status switch
    {
        CryptoStatus.Safe => "crypto-status-safe",
        CryptoStatus.Deprecated => "crypto-status-deprecated",
        _ => "crypto-status-broken",
    };

    public static string StatusLabel(CryptoStatus status) => status switch
    {
        CryptoStatus.Safe => T("Safe"),
        CryptoStatus.Deprecated => T("Deprecated"),
        _ => T("Broken"),
    };

    public static string QuantumClass(QuantumSafety quantum) => quantum switch
    {
        QuantumSafety.Safe => "crypto-quantum-safe",
        QuantumSafety.Weakened => "crypto-quantum-weakened",
        _ => "crypto-quantum-vulnerable",
    };

    public static string QuantumLabel(QuantumSafety quantum) => quantum switch
    {
        QuantumSafety.Safe => T("Quantum-safe"),
        QuantumSafety.Weakened => T("Weakened by quantum"),
        _ => T("Vulnerable to quantum"),
    };

    public static string RoleLabel(CryptoCoinRole role) => role switch
    {
        CryptoCoinRole.Signatures => T("Signatures"),
        _ => T("Hashing"),
    };

    public static string CategoryLabel(CryptoCategory category) => category switch
    {
        CryptoCategory.SymmetricEncryption => T("Symmetric encryption"),
        CryptoCategory.Hash => T("Hash"),
        CryptoCategory.PasswordHashing => T("Password hashing"),
        CryptoCategory.Asymmetric => T("Asymmetric"),
        _ => T("Post-quantum"),
    };
}
