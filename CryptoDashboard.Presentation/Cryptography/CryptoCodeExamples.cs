namespace CryptoDashboard.Presentation.Cryptography;

/// <summary>
/// The .NET C# examples of the cryptographic algorithm pages. An algorithm that should not be used for new data shows
/// the example of its replacement, so the page never teaches the broken call. The examples are compiled against .NET 11
/// in the development environment; the NSec examples need the NSec.Cryptography NuGet package.
/// </summary>
public static class CryptoCodeExamples
{
    private const string AesGcm = """
        using System.Security.Cryptography;
        using System.Text;

        // AES-256-GCM encrypts and authenticates. The nonce must be unique for every message under the same key.
        byte[] key = RandomNumberGenerator.GetBytes(32);     // 256-bit key: keep it secret, store it in a key vault
        byte[] nonce = RandomNumberGenerator.GetBytes(12);   // 96-bit nonce, generated fresh for each message
        byte[] plaintext = Encoding.UTF8.GetBytes("secret message");
        byte[] ciphertext = new byte[plaintext.Length];
        byte[] tag = new byte[16];

        using var aes = new AesGcm(key, tagSizeInBytes: 16);
        aes.Encrypt(nonce, plaintext, ciphertext, tag);

        // Store nonce, ciphertext and tag together. Decrypt throws CryptographicException if any byte was changed.
        byte[] decrypted = new byte[ciphertext.Length];
        aes.Decrypt(nonce, ciphertext, tag, decrypted);
        """;

    private const string ChaCha20Poly1305Example = """
        using System.Security.Cryptography;
        using System.Text;

        // ChaCha20-Poly1305 is available where the platform provides it.
        if (!ChaCha20Poly1305.IsSupported)
        {
            throw new PlatformNotSupportedException("ChaCha20-Poly1305 is not available on this platform.");
        }

        byte[] key = RandomNumberGenerator.GetBytes(32);     // 256-bit key
        byte[] nonce = RandomNumberGenerator.GetBytes(12);   // 96-bit nonce, unique per message
        byte[] plaintext = Encoding.UTF8.GetBytes("secret message");
        byte[] ciphertext = new byte[plaintext.Length];
        byte[] tag = new byte[16];

        using var chacha = new ChaCha20Poly1305(key);
        chacha.Encrypt(nonce, plaintext, ciphertext, tag);

        byte[] decrypted = new byte[ciphertext.Length];
        chacha.Decrypt(nonce, ciphertext, tag, decrypted);
        """;

    private const string Sha256 = """
        using System.Security.Cryptography;
        using System.Text;

        // The SHA-256 digest of a message is 32 bytes.
        byte[] digest = SHA256.HashData(Encoding.UTF8.GetBytes("hello"));
        string hex = Convert.ToHexString(digest);

        // Hash a large file as a stream, without loading it all into memory.
        using var stream = File.OpenRead("download.bin");
        byte[] fileDigest = SHA256.HashData(stream);
        """;

    private const string Sha3 = """
        using System.Security.Cryptography;
        using System.Text;

        // SHA3-256 is available where the platform provides SHA-3 support.
        if (!SHA3_256.IsSupported)
        {
            throw new PlatformNotSupportedException("SHA-3 is not available on this platform.");
        }

        byte[] digest = SHA3_256.HashData(Encoding.UTF8.GetBytes("hello"));
        """;

    private const string Argon2id = """
        // Requires the NuGet package Konscious.Security.Cryptography.Argon2.
        using System.Security.Cryptography;
        using System.Text;
        using Konscious.Security.Cryptography;

        byte[] salt = RandomNumberGenerator.GetBytes(16);   // random salt, stored with the hash
        var argon2 = new Argon2id(Encoding.UTF8.GetBytes("correct horse battery staple"))
        {
            Salt = salt,
            DegreeOfParallelism = 1,
            Iterations = 2,
            MemorySize = 19 * 1024,   // 19 MiB, given in KiB
        };
        byte[] hash = argon2.GetBytes(32);

        // To verify a login, hash the attempt with the same salt and settings, then compare
        // the two hashes with CryptographicOperations.FixedTimeEquals.
        """;

    private const string Pbkdf2 = """
        using System.Security.Cryptography;

        byte[] salt = RandomNumberGenerator.GetBytes(16);   // random salt, stored with the hash
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(
            password: "correct horse battery staple",
            salt: salt,
            iterations: 600_000,
            hashAlgorithm: HashAlgorithmName.SHA256,
            outputLength: 32);

        // To verify a login, derive again with the stored salt and iterations, then compare
        // the two hashes with CryptographicOperations.FixedTimeEquals.
        """;

    private const string Rsa = """
        using System.Security.Cryptography;
        using System.Text;

        // 3072-bit keys are the NIST recommendation beyond 2030. 2048 bits is the minimum.
        using var rsa = RSA.Create(3072);
        byte[] data = Encoding.UTF8.GetBytes("hello");

        // Signatures use PSS padding.
        byte[] signature = rsa.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
        bool valid = rsa.VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);

        // Encryption uses OAEP. RSA only encrypts small data, so use hybrid encryption for larger messages.
        byte[] cipher = rsa.Encrypt(data, RSAEncryptionPadding.OaepSHA256);
        byte[] plain = rsa.Decrypt(cipher, RSAEncryptionPadding.OaepSHA256);
        """;

    private const string EcdsaP256 = """
        using System.Security.Cryptography;
        using System.Text;

        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        byte[] data = Encoding.UTF8.GetBytes("hello");

        // The library creates a fresh nonce for every signature.
        byte[] signature = ecdsa.SignData(data, HashAlgorithmName.SHA256);
        bool valid = ecdsa.VerifyData(data, signature, HashAlgorithmName.SHA256);
        """;

    private const string Ed25519 = """
        // Requires the NuGet package NSec.Cryptography. .NET has no built-in Ed25519 in this version.
        using System.Text;
        using NSec.Cryptography;

        using Key key = Key.Create(SignatureAlgorithm.Ed25519);
        byte[] data = Encoding.UTF8.GetBytes("hello");

        // Signatures are deterministic: no random number is needed for each one.
        byte[] signature = SignatureAlgorithm.Ed25519.Sign(key, data);
        bool valid = SignatureAlgorithm.Ed25519.Verify(key.PublicKey, data, signature);
        """;

    private const string X25519 = """
        // Requires the NuGet package NSec.Cryptography. .NET has no built-in X25519 in this version.
        using NSec.Cryptography;

        KeyAgreementAlgorithm algorithm = KeyAgreementAlgorithm.X25519;
        using Key alice = Key.Create(algorithm);
        using Key bob = Key.Create(algorithm);

        // Each side combines its own private key with the other side's public key.
        // Both get the same shared secret. Never use the raw secret as a key: derive one with HKDF first.
        using SharedSecret? secretAlice = algorithm.Agree(alice, bob.PublicKey);
        using SharedSecret? secretBob = algorithm.Agree(bob, alice.PublicKey);
        """;

    private const string MlKem = """
        using System.Security.Cryptography;

        if (!MLKem.IsSupported)
        {
            throw new PlatformNotSupportedException("ML-KEM is not available on this platform.");
        }

        // The recipient generates a key pair and shares the public (encapsulation) key.
        using MLKem recipient = MLKem.GenerateKey(MLKemAlgorithm.MLKem768);
        byte[] publicKey = recipient.ExportEncapsulationKey();

        // The sender encapsulates a fresh shared secret with that public key.
        using MLKem sender = MLKem.ImportEncapsulationKey(MLKemAlgorithm.MLKem768, publicKey);
        sender.Encapsulate(out byte[] ciphertext, out byte[] senderSecret);

        // The recipient decapsulates the ciphertext and recovers the same secret.
        byte[] recipientSecret = recipient.Decapsulate(ciphertext);
        // Derive symmetric keys from the secret with HKDF, as for any key agreement.
        """;

    private const string MlDsa = """
        using System.Security.Cryptography;
        using System.Text;

        if (!MLDsa.IsSupported)
        {
            throw new PlatformNotSupportedException("ML-DSA is not available on this platform.");
        }

        using MLDsa signer = MLDsa.GenerateKey(MLDsaAlgorithm.MLDsa65);
        byte[] data = Encoding.UTF8.GetBytes("hello");

        // The context is an optional label of up to 255 bytes. An empty one is used here.
        byte[] context = [];
        byte[] signature = signer.SignData(data, context);

        using MLDsa verifier = MLDsa.ImportMLDsaPublicKey(MLDsaAlgorithm.MLDsa65, signer.ExportMLDsaPublicKey());
        bool valid = verifier.VerifyData(data, signature, context);
        """;

    private const string SlhDsa = """
        #pragma warning disable SYSLIB5006   // SLH-DSA is an evaluation-only API in .NET 11
        using System.Security.Cryptography;
        using System.Text;

        if (!SlhDsa.IsSupported)
        {
            throw new PlatformNotSupportedException("SLH-DSA is not available on this platform.");
        }

        using SlhDsa signer = SlhDsa.GenerateKey(SlhDsaAlgorithm.SlhDsaSha2_128s);
        byte[] data = Encoding.UTF8.GetBytes("hello");

        // Signatures are large: check the size limits of the protocol before adopting this algorithm.
        byte[] context = [];
        byte[] signature = signer.SignData(data, context);

        using SlhDsa verifier = SlhDsa.ImportSlhDsaPublicKey(SlhDsaAlgorithm.SlhDsaSha2_128s, signer.ExportSlhDsaPublicKey());
        bool valid = verifier.VerifyData(data, signature, context);
        """;

    private static readonly IReadOnlyDictionary<string, string> BySlug = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["aes-256-gcm"] = AesGcm,
        ["chacha20-poly1305"] = ChaCha20Poly1305Example,
        ["triple-des"] = AesGcm,
        ["des"] = AesGcm,
        ["rc4"] = ChaCha20Poly1305Example,
        ["sha-256"] = Sha256,
        ["sha3-256"] = Sha3,
        ["sha-1"] = Sha256,
        ["md5"] = Sha256,
        ["argon2id"] = Argon2id,
        ["pbkdf2"] = Pbkdf2,
        ["rsa"] = Rsa,
        ["dsa"] = EcdsaP256,
        ["ecdsa-p256"] = EcdsaP256,
        ["ed25519"] = Ed25519,
        ["ecdh-x25519"] = X25519,
        ["ml-kem"] = MlKem,
        ["ml-dsa"] = MlDsa,
        ["slh-dsa"] = SlhDsa,
        ["sike"] = MlKem,
    };

    /// <summary>The example of the algorithm with the slug, or null when there is none.</summary>
    public static string? For(string slug) => BySlug.GetValueOrDefault(slug);
}
