using CryptoDashboard.Domain.Quantum;

namespace CryptoUpdater.Quantum;

/// <summary>
/// The assessment of one coin's quantum readiness, as the public plans of its developers stood on <see cref="QuantumReadinessCatalog.Reviewed"/>.
/// </summary>
internal sealed record QuantumAssessment(
    string Symbol,
    string Name,
    QuantumStage Stage,
    string Signatures,
    string[] Problems,
    string[] Solutions,
    string Timeline,
    string[] Sources);

/// <summary>
/// The quantum readiness of the coins the dashboard follows. The text is written by hand from the coins' own announcements and
/// the public trackers, and each run writes it to the feed with the market figures of the day. A change of a plan is made here:
/// set the stage, the solutions and the timeline, and move <see cref="Reviewed"/> to the day of the review. The stages are
/// described on <see cref="QuantumStage"/>; a coin is at the stage its developers have reached in public.
/// </summary>
internal static class QuantumReadinessCatalog
{
    /// <summary>The day the assessments below were last reviewed.</summary>
    public static readonly DateOnly Reviewed = new(2026, 12, 18);

    public static readonly IReadOnlyList<QuantumAssessment> Coins =
    [
        new("BTCUSDT", "Bitcoin", QuantumStage.Proposed,
            "ECDSA and Schnorr signatures on secp256k1",
            [
                "Once an output is spent its public key is on the chain, and a quantum computer could derive the private key of the coins still held at it.",
                "Coins in addresses that already show a public key are exposed: old pay-to-public-key outputs, reused addresses and Taproot outputs.",
                "DefiLlama's quantum readiness tracker counted 34.1% of the supply as exposed on 7 December 2026.",
                "Every holder and wallet would have to adopt a fork that changes the signature scheme.",
            ],
            [
                "BIP-360 (pay-to-Merkle-root, P2MR) is a new output type without the key-path spend, which the proposals name as the most exposed path. It is a draft merged into the BIP repository in February 2026.",
                "BIP-361 (post-quantum migration and legacy signature sunset) would end ECDSA and Schnorr spends in phases and freeze the coins not moved to a new scheme. It is a draft with no activation, and it depends on BIP-360. Freezing coins is disputed.",
            ],
            "No activation date. A co-author of the proposals estimates about seven years for a full migration once the community agrees.",
            [
                "https://github.com/bitcoin/bips",
                "https://www.theblock.co/amp/post/397556/bitcoin-researchers-propose-phased-sunset-of-legacy-signatures-to-address-quantum-risks",
                "https://defillama.com/quantum-readiness/bitcoin",
            ]),
        new("ETHUSDT", "Ethereum", QuantumStage.Testnet,
            "ECDSA on secp256k1 for accounts, BLS12-381 for validator attestations",
            [
                "An account's public key is visible after its first transaction, so a quantum computer could take an account that has sent one.",
                "Validator attestations use BLS signatures, which a quantum computer would break as well.",
                "Smart-contract wallets are exposed through the signature scheme their code verifies.",
            ],
            [
                "Post-quantum signature precompiles come first, then post-quantum transactions, then signature aggregation.",
                "The roadmap stages the work: an intermediate minimum-viable level J* and full resistance at L*.",
                "EIP-8141 is a draft that lays groundwork in account abstraction but does not add post-quantum signatures itself.",
                "More than ten client teams take part in weekly post-quantum interop devnets, as of April 2026.",
            ],
            "The Ethereum Foundation targets the first half of 2027 for quantum-resistant transactions on mainnet, and full protection around 2029. These are planning targets, not fixed dates. Ethlabs proposes readiness by 2027.",
            [
                "https://ethereum.org/roadmap/security/quantum-resistance/",
                "https://pq.ethereum.org/",
                "https://theblock.co/news/ecosystems/2026-09-08-ethereum-foundation-quantum-resistance-2029-413716",
            ]),
        new("SOLUSDT", "Solana", QuantumStage.Proposed,
            "Ed25519 for accounts and votes",
            [
                "An account's public key is on the chain once it signs, so a quantum computer could take the assets of such an account.",
                "Consensus uses elliptic-curve signatures, so the network itself is exposed, not only its accounts.",
            ],
            [
                "Recovery keys: a user registers a backup key under another signature scheme, which protects the assets of the account. This is the quantum-resistant asset protection.",
                "Quantumglow replaces the elliptic-curve signatures of consensus with hash-based ones.",
            ],
            "The Solana Foundation targets 31 March 2027 for the recovery keys on mainnet and the end of 2027 for Quantumglow. Both were announced in December 2026 and are not live.",
            [
                "https://solana.com/news/solana-is-going-post-quantum",
                "https://solana.com/news/post-quantum-update-december-14",
                "https://crypto.news/solana-accelerates-quantum-security-upgrade-for-march-2027-rollout/",
            ]),
        new("XRPUSDT", "XRP Ledger", QuantumStage.Testnet,
            "ECDSA and Ed25519 keys",
            [
                "An account signs with an elliptic-curve key, and its public key is visible once it has sent a transaction.",
            ],
            [
                "Native key rotation already lets an account replace its key without changing its address or moving its funds.",
                "ML-DSA signatures are being tested on AlphaNet, the test network.",
                "The last phase of Ripple's roadmap is a native amendment that adds post-quantum signatures to the ledger.",
            ],
            "Ripple's four-phase roadmap, published in April 2026, aims for full quantum resistance by 2028.",
            [
                "https://ripple.com/insights/post-quantum-readiness-on-the-xrp-ledger/",
                "https://crypto.news/ripple-maps-quantum-resistant-xrp-ledger-by-2028/",
            ]),
        new("ADAUSDT", "Cardano", QuantumStage.Proposed,
            "Ed25519 signatures and VRF on Curve25519",
            [
                "An address's public key is visible once an output from it is spent.",
                "Proof of stake uses elliptic-curve signatures and a VRF, which a quantum computer could break as well.",
            ],
            [
                "Hoskinson's migration draft of 3 December 2026 pairs the current signature with a post-quantum one during the transition, so the existing history stays verifiable.",
                "IOG's research builds post-quantum replacements for the core primitives, including the signatures of proof of stake.",
                "A CIP for a quantum-proof wallet is under review.",
            ],
            "Press reports name 2027 for full post-quantum security, but the plan is a draft and no upgrade is approved. The official roadmap still lists post-quantum cryptography as research under CPS-0027 and CPS-0030.",
            [
                "https://cardano.org/news/2026-06-19-cardano-vision-2026/",
                "https://crypto.news/cardano-post-quantum-migration-roadmap/",
                "https://altcoinbuzz.io/cardano-post-quantum-roadmap-draft",
            ]),
        new("DOGEUSDT", "Dogecoin", QuantumStage.Research,
            "ECDSA on secp256k1",
            [
                "Dogecoin signs like Bitcoin, so a public key is visible once an output is spent, and a quantum computer could take the coins held at it.",
            ],
            [
                "Developers are working on flagging post-quantum transactions: a quantum-safe proof transaction is sent alongside a normal one.",
                "The network would still need a further upgrade before it is protected.",
            ],
            "No date. The work is not finished.",
            [
                "https://dlnews.com/articles/defi/dogecoin-developers-prepare-for-quantum-threat",
            ]),
        new("BCHUSDT", "Bitcoin Cash", QuantumStage.NoPublicPlan,
            "ECDSA and Schnorr on secp256k1",
            [
                "It signs like Bitcoin, so a public key is visible once an output is spent.",
            ],
            [
                "No post-quantum proposal was found in public sources in December 2026.",
            ],
            "None published.",
            []),
        new("DOTUSDT", "Polkadot", QuantumStage.Research,
            "Sr25519 and Ed25519 for accounts, elliptic-curve VRF in consensus",
            [
                "Accounts sign with elliptic-curve keys, and consensus uses elliptic-curve VRFs for randomness and validator selection.",
            ],
            [
                "The Web3 Foundation's roadmap replaces the consensus primitives with post-quantum ones, including a hash-based randomness beacon.",
                "A Fellows RFC for post-quantum accounts describes a hybrid upgrade transaction, which the Vault wallet would support.",
            ],
            "No mainnet date. The roadmap is a forum proposal and the RFC is a draft.",
            [
                "https://forum.polkadot.network/t/post-quantum-cryptography-roadmap-for-polkadot-and-jam/13232",
                "https://polkadot-fellows.github.io/RFCs/new/0000-pq_accounts.html",
            ]),
        new("TRXUSDT", "TRON", QuantumStage.Testnet,
            "ECDSA on secp256k1, as in Ethereum",
            [
                "An account's public key is visible once it has sent a transaction, so a quantum computer could take its funds.",
            ],
            [
                "A post-quantum signature upgrade was activated on the Nile test network in July 2026.",
            ],
            "Justin Sun expects a complete post-quantum solution in the first quarter of 2027. Earlier reports named the third quarter of 2026 for mainnet, and that target has been replaced.",
            [
                "https://crypto.news/justin-sun-sets-2026-timeline-for-tron-quantum-resistant-upgrade/",
                "https://beincrypto.com/tron-quantum-resistant-mainnet-2026/",
            ]),
        new("LTCUSDT", "Litecoin", QuantumStage.Discussed,
            "ECDSA on secp256k1 for ordinary transactions",
            [
                "Ordinary transactions sign with ECDSA, which a quantum computer could break.",
                "Litecoin's official claim in November 2025 that MWEB addresses are quantum resistant was retracted. The switch commitments stop a quantum attacker from creating coins inside MWEB, but they do not protect individual MWEB coins from theft.",
            ],
            [
                "Activating the MWEB switch has been discussed. The MWEB developers have said that activating it would reveal transaction amounts when spent, which would end the confidentiality of MWEB.",
                "No Litecoin Improvement Proposal addresses post-quantum signatures.",
            ],
            "None. On 6 December 2026 the official account said the developers are looking into the best way forward.",
            [
                "https://defillama.com/quantum-readiness/litecoin",
                "https://www.cryptotimes.io/2026/06/23/litecoin-summit-day-1-quantum-warnings-privacy-coin-breakthroughs-micas-looming-deadline/",
            ]),
    ];
}
