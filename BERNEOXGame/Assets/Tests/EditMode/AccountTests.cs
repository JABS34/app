using Berneox.Account;
using NUnit.Framework;

namespace Berneox.Survival.Tests
{
    public sealed class AccountTests
    {
        [Test]
        public void SomebodyNewIsAskedHowToEnter()
        {
            Assert.That(new PlayerAccount().HasEntered, Is.False);
            Assert.That(PlayerAccount.Guest().HasEntered, Is.True);
            Assert.That(PlayerAccount.Google("Ana").Kind, Is.EqualTo(AccountKind.Google));
        }

        [TestCase(-1)]
        [TestCase(3)]
        [TestCase(99)]
        public void AnUnknownKindCountsAsNobody(int stored)
        {
            PlayerAccount account = new PlayerAccount { kind = stored, name = "x" }.Checked();
            Assert.That(account.HasEntered, Is.False);
            Assert.That(account.name, Is.Empty);
        }

        [TestCase("  Ana   María \n", "Ana María")]
        [TestCase("A\u0007n\u200Ba", "Ana")]
        [TestCase("Un nombre larguísimo que no cabría en ningún botón", "Un nombre larguísimo que")]
        [TestCase("Leo \uD83E\uDD89", "Leo \uD83E\uDD89")]
        [TestCase(null, "")]
        public void NamesAlwaysFit(string given, string kept)
        {
            Assert.That(PlayerAccount.CleanName(given), Is.EqualTo(kept));
            Assert.That(PlayerAccount.Google(given).name, Is.EqualTo(kept));
        }

        [Test]
        public void HalfALetterIsDropped() => Assert.That(PlayerAccount.CleanName("roto " + '\uD83E'), Is.EqualTo("roto"));

        [Test]
        public void BuyingNeedsAnAccountAndAServer()
        {
            Assert.That(Purchases.GateFor(null, true), Is.EqualTo(PurchaseGate.NeedsAccount));
            Assert.That(Purchases.GateFor(new PlayerAccount(), true), Is.EqualTo(PurchaseGate.NeedsAccount));
            Assert.That(Purchases.GateFor(PlayerAccount.Guest(), true), Is.EqualTo(PurchaseGate.NeedsAccount));
            // What the phone says about itself is not enough to charge or to give anything.
            Assert.That(Purchases.GateFor(PlayerAccount.Google("Ana"), false), Is.EqualTo(PurchaseGate.NeedsServer));
            Assert.That(Purchases.GateFor(PlayerAccount.Google("Ana"), true), Is.EqualTo(PurchaseGate.Open));
        }

        [TestCase("123456789012-abcdefghij0123456789klmnopqrstuv.apps.googleusercontent.com", true)]
        [TestCase("abc-abcdefghij.apps.googleusercontent.com", false)]
        [TestCase("123456789012-abcdefghij", false)]
        [TestCase("123456789012-ABCDEFGHIJ.apps.googleusercontent.com", false)]
        [TestCase("https://123456789012-abcdefghij.apps.googleusercontent.com", false)]
        [TestCase("PEGA-AQUI-TU-CLIENTE-WEB", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void OnlyRealIdentifiersOfGoogleCount(string id, bool valid) =>
            Assert.That(new GoogleClient { webClientId = id }.IsValid, Is.EqualTo(valid));

        [TestCase("GOCSPX-abcdef", true)]
        [TestCase("{\"client_secret\":\"x\"}", true)]
        [TestCase("123456789012-abcdefghij.apps.googleusercontent.com", false)]
        public void ASecretIsRecognised(string text, bool secret) => Assert.That(GoogleClient.LooksLikeSecret(text), Is.EqualTo(secret));
    }
}
