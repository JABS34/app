using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Berneox.Legal;
using NUnit.Framework;

public sealed class LegalTests
{
    private const LegalFeatures Everything = LegalFeatures.Google | LegalFeatures.Ads | LegalFeatures.Shop | LegalFeatures.Duels;

    private static string TextOf(string id, [CallerFilePath] string here = "") =>
        File.ReadAllText(Path.Combine(Path.GetDirectoryName(here), "../../Resources/BERNEOX/Legal", id + ".txt"));

    private static LegalOwner Owner() => new LegalOwner { name = "Una Persona", address = "Calle Uno 1", country = "Ecuador", mail = "hola@ejemplo.com", date = "1 de febrero de 2027", reviewedBy = "Otra Persona" };

    private static IEnumerable<LegalFeatures> EveryApp() => Enumerable.Range(0, (int)Everything + 1).Select(i => (LegalFeatures)i);

    private static string Whole(string id, LegalFeatures features, LegalOwner owner = null) =>
        string.Join("\n", LegalTexts.Read(TextOf(id), owner ?? Owner(), features).Select(p => p.Text));

    [Test]
    public void TheFourTextsAreThereAndBeginWithTheirTitle()
    {
        Assert.AreEqual(4, LegalTexts.All.Count);
        foreach (LegalDocument document in LegalTexts.All)
            foreach (LegalFeatures features in EveryApp())
            {
                List<LegalPart> parts = LegalTexts.Read(TextOf(document.Id), Owner(), features);
                Assert.AreEqual(LegalKind.Title, parts[0].Kind);
                Assert.AreEqual(document.Title, parts[0].Text);
                Assert.AreEqual(1, parts.Count(p => p.Kind == LegalKind.Title), document.Id);
                Assert.Greater(parts.Count, 12, document.Id);
                for (int i = 1; i < parts.Count; i++)
                    Assert.IsFalse(parts[i - 1].Kind == LegalKind.Heading && parts[i].Kind == LegalKind.Heading, "a heading with nothing under it: " + parts[i - 1].Text);
                Assert.AreNotEqual(LegalKind.Heading, parts[parts.Count - 1].Kind);
            }
    }

    [Test]
    public void TheyOnlySpeakOfWhatTheAppHas()
    {
        Assert.IsFalse(Whole("privacidad", LegalFeatures.None).Contains("AdMob"));
        Assert.IsFalse(Whole("privacidad", LegalFeatures.None).Contains("servidor"));
        StringAssert.Contains("no pide permiso para usar internet", Whole("privacidad", LegalFeatures.None));
        Assert.IsFalse(Whole("privacidad", LegalFeatures.Ads).Contains("no pide permiso para usar internet"));
        StringAssert.Contains("AdMob", Whole("privacidad", LegalFeatures.Ads));
        string duels = Whole("privacidad", LegalFeatures.Duels);
        StringAssert.Contains("un número al azar de cada teléfono", duels);
        StringAssert.Contains("Estados Unidos, en Supabase", duels);
        Assert.IsFalse(duels.Contains("no pide permiso para usar internet") || duels.Contains("Google Play") || duels.Contains("Unión Europea"));
        StringAssert.Contains("Unión Europea", Whole("privacidad", LegalFeatures.Shop));
        Assert.IsFalse(Whole("privacidad", LegalFeatures.Shop).Contains("juegas a la vez"));
        StringAssert.Contains("Dale el código solo a quien conozcas", Whole("terminos", LegalFeatures.Duels));
        StringAssert.Contains("número de pedido", Whole("privacidad", Everything));
        StringAssert.Contains("no se vende nada", Whole("terminos", LegalFeatures.None));
        Assert.IsFalse(Whole("terminos", Everything).Contains("no se vende nada"));
        StringAssert.Contains("Google Play", Whole("reembolsos", Everything));
    }

    [Test]
    public void WhatTheOwnerHasNotWrittenIsSeen()
    {
        Assert.IsFalse(new LegalOwner().IsComplete);
        Assert.AreEqual(6, new LegalOwner().Missing().Count());
        StringAssert.Contains(LegalTexts.Blank, Whole("terminos", Everything, new LegalOwner()));
        Assert.IsTrue(Owner().IsComplete);
        foreach (LegalDocument document in LegalTexts.All)
        {
            Assert.IsFalse(Whole(document.Id, Everything).Contains(LegalTexts.Blank));
            Assert.IsFalse(Whole(document.Id, Everything).Contains("{"));
        }
    }

    [TestCase("", false), TestCase("hola", false), TestCase("hola@", false), TestCase("hola@casa", false), TestCase("a b@c.com", false), TestCase("a@b@c.com", false), TestCase("a@b.", false), TestCase("hola@ejemplo.com", true)]
    public void AMailHasToLookLikeOne(string mail, bool good)
    {
        LegalOwner owner = Owner();
        owner.mail = mail;
        Assert.AreEqual(good, owner.IsComplete);
    }

    [Test]
    public void AMistakeInATextIsNotSilent()
    {
        Assert.Throws<FormatException>(() => LegalTexts.Read("[nada] hola", Owner(), Everything));
        Assert.Throws<FormatException>(() => LegalTexts.Read("[tienda hola", Owner(), Everything));
        Assert.Throws<FormatException>(() => LegalTexts.Read("hola {otra}", Owner(), Everything));
        Assert.IsEmpty(LegalTexts.Read(null, null, LegalFeatures.None));
    }

    [Test]
    public void TheyDoNotHurryNorPromiseWhatNobodyCanGive()
    {
        foreach (LegalDocument document in LegalTexts.All)
        {
            string text = Whole(document.Id, Everything).ToLowerInvariant();
            foreach (string word in new[] { "100 %", "garantizamos", "coins" }) Assert.IsFalse(text.Contains(word), document.Id + ": " + word);
        }
    }
}
