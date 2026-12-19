using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tide.View;
using UnityEngine;

namespace Tide.Tests
{
    // Copied from BOUNCY's tests together with ArabicShaper.
    public class ArabicShaperTests
    {
        [Test]
        public void LamAlef_BecomesLigature()
        {
            string shaped = ArabicShaper.ApplyForms("لا");
            Assert.AreEqual("ﻻ", shaped);
        }

        [Test]
        public void JoiningForms_InitialMedialFinal()
        {
            // ب ب ب → initial, medial, final
            string shaped = ArabicShaper.ApplyForms("ببب");
            Assert.AreEqual("ﺑﺒﺐ", shaped);
        }

        [Test]
        public void Numbers_KeepLeftToRightOrder()
        {
            string display = ArabicShaper.Shape("اجمع 150 عملة");
            StringAssert.Contains("150", display);
            Assert.IsFalse(display.Contains("051"));
        }

        [Test]
        public void NonArabic_IsUnchanged()
        {
            Assert.AreEqual("Hello 123", ArabicShaper.Shape("Hello 123"));
        }

        // Words that broke in game 2 (TMP font features moved letters there; game 3 uses legacy Text,
        // but the shaping itself must still be exact). Expected strings are in visual (left to right) order.
        // A letter that stands alone is written as its base letter: our fonts (Lalezar, Cairo) have no
        // isolated presentation forms, and without a shaping engine the base letter draws the isolated shape.

        [Test]
        public void Qazah_ZayIsFinal_AndHahStandsAlone()
        {
            // Arrange: qaf joins the zay; the zay never joins forward, so the hah is alone.
            const string word = "قزح";

            // Act
            string display = ArabicShaper.Shape(word);

            // Assert: hah (base letter), zay (final), qaf (initial)
            Assert.AreEqual("حﺰﻗ", display);
        }

        [Test]
        public void Jawahir_KeepsAllFiveLetters_InTheirForms()
        {
            // Arrange: jeem joins waw; waw and alef never join forward; heh joins reh.
            const string word = "جواهر";

            // Act
            string display = ArabicShaper.Shape(word);

            // Assert: no letter dropped (game 2 lost the reh), each in the right form
            Assert.AreEqual(5, display.Length);
            Assert.AreEqual("ﺮﻫاﻮﺟ", display);
        }

        [Test]
        public void QawsQazah_TwoWords_StayInRightToLeftOrder()
        {
            // Arrange
            const string phrase = "قوس قزح";

            // Act
            string display = ArabicShaper.Shape(phrase);

            // Assert: the second word shows on the left, the first on the right
            Assert.AreEqual("حﺰﻗ سﻮﻗ", display);
        }

        [Test]
        public void LettersStandingAlone_AreBaseLetters_NotIsolatedForms()
        {
            // Arrange: «الاعدادات» ends in four letters that stand alone (alef, dal, alef, teh).
            // Before the fix they were isolated presentation forms, which the fonts lack, so the end
            // of the word was drawn by another font.
            const string word = "الاعدادات";

            // Act
            string display = ArabicShaper.Shape(word);

            // Assert: teh alef dal alef | dal (final) ain (initial) lam-alef alef
            Assert.AreEqual("تاداﺪﻋﻻا", display);
        }

        [Test]
        public void Hamza_NeverJoins_SoTheLetterBeforeItIsFinal()
        {
            // Arrange: in «شيء» the yeh is the last joining letter; the hamza joins nothing.
            const string word = "شيء";

            // Act
            string display = ArabicShaper.Shape(word);

            // Assert: hamza (base letter), yeh (final), sheen (initial)
            Assert.AreEqual("ءﻲﺷ", display);
        }

        [Test]
        public void EveryShapedLetter_IsInTheGameFonts()
        {
            // Arrange: every letter alone, first, in the middle and last in a word, plus the lam-alef
            // ligatures, run through the shaper and checked against the title and body fonts.
            const string letters = "ءآأؤإئابةتثجحخدذرزسشصضطظعغفقكلمنهوىي";
            var words = new List<string> { "لا", "بلا", "لأ", "بلأ", "لإ", "بلإ", "لآ", "بلآ", "شيء", "الاعدادات" };
            foreach (char c in letters)
            {
                words.Add(c.ToString());
                words.Add(c + "ب");
                words.Add("ب" + c + "ب");
                words.Add("ب" + c);
            }
            // The fonts' own character tables: Font.HasCharacter also says yes for glyphs a system font would lend.
            string dir = System.IO.Path.Combine(Application.dataPath, "_Project/Resources/Fonts");
            var fonts = new[] { "Lalezar-Regular.ttf", "Cairo-Bold.ttf" };

            // Act
            var missing = new List<string>();
            foreach (var name in fonts)
            {
                var has = TrueTypeCmap.Characters(System.IO.Path.Combine(dir, name));
                // the table was read right: it has alef and lacks a Chinese character no game font has
                Assert.IsTrue(has.Contains('ا'), name + ": alef not found, cmap not read");
                Assert.IsFalse(has.Contains('一'), name + ": a Chinese character found, cmap not read");
                foreach (var w in words)
                    foreach (char ch in ArabicShaper.Shape(w))
                        if (ch != ' ' && !has.Contains(ch)) missing.Add($"{name}: U+{(int)ch:X4} from «{w}»");
            }

            // Assert: nothing has to come from another font
            Assert.IsEmpty(missing, string.Join("\n", missing.Distinct()));
        }

        [Test]
        public void Reorder_ReversesRtlRuns()
        {
            // Logical "ab" in Arabic letters (non-joining alef + dal) → reversed visually.
            string display = ArabicShaper.Shape("اد");
            Assert.AreEqual(2, display.Length);
            Assert.AreEqual('د', display[0]); // dal (alone, so its base letter) shown first (leftmost)
        }
    }
}
