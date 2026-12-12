using NUnit.Framework;
using Tide.View;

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

        [Test]
        public void Reorder_ReversesRtlRuns()
        {
            // Logical "ab" in Arabic letters (non-joining alef + dal) → reversed visually.
            string display = ArabicShaper.Shape("اد");
            Assert.AreEqual(2, display.Length);
            Assert.AreEqual('ﺩ', display[0]); // dal (isolated, alef doesn't join forward) shown first (leftmost)
        }
    }
}
