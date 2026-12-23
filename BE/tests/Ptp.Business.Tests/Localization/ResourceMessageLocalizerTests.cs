using System;
using System.Globalization;
using NUnit.Framework;
using Ptp.Common.Constants;
using Ptp.Common.Enums;
using Ptp.Common.Localization;

namespace Ptp.Business.Tests.Localization {
    [TestFixture]
    public sealed class ResourceMessageLocalizerTests {
        #region Fields

        private ResourceMessageLocalizer m_localizer = null!;

        #endregion Fields

        #region Methods

        [SetUp]
        public void SetUp() {
            m_localizer = new ResourceMessageLocalizer();
        }

        [Test]
        public void GetText_ReturnsEnglishAndFrenchAndFallbackForMissingKey() {
            string englishText = m_localizer.GetText(LocalizationKeys.VALIDATION_REQUIRED_TOP, new CultureInfo("en"));
            string frenchText = m_localizer.GetText(LocalizationKeys.VALIDATION_REQUIRED_TOP, new CultureInfo("fr"));
            string missingKey = m_localizer.GetText("Unknown.Key", new CultureInfo("en"));

            Assert.That(englishText, Is.EqualTo("Please fill all required fields."));
            Assert.That(frenchText, Is.EqualTo("Veuillez remplir tous les champs obligatoires"));
            Assert.That(missingKey, Is.EqualTo("Unknown.Key"));
        }

        [Test]
        public void GetStatusLabel_ReturnsAllStatusesAndThrowsForUnsupportedStatus() {
            CultureInfo english = new CultureInfo("en");
            CultureInfo french = new CultureInfo("fr");

            Assert.That(m_localizer.GetStatusLabel(JourneyStatus.Planning, english), Is.EqualTo("Planning"));
            Assert.That(m_localizer.GetStatusLabel(JourneyStatus.InProgress, english), Is.EqualTo("In progress"));
            Assert.That(m_localizer.GetStatusLabel(JourneyStatus.Finished, english), Is.EqualTo("Finished"));

            Assert.That(m_localizer.GetStatusLabel(JourneyStatus.Planning, french), Is.EqualTo("Planifier"));
            Assert.That(m_localizer.GetStatusLabel(JourneyStatus.InProgress, french), Is.EqualTo("En cours"));
            Assert.That(m_localizer.GetStatusLabel(JourneyStatus.Finished, french), Is.EqualTo("Terminé"));

            Assert.Throws<ArgumentOutOfRangeException>(
                () => m_localizer.GetStatusLabel((JourneyStatus)999, english));
        }

        [Test]
        public void IsFrench_HandlesNullEnglishAndFrenchCultures() {
            Assert.That(m_localizer.IsFrench(null!), Is.False);
            Assert.That(m_localizer.IsFrench(new CultureInfo("en")), Is.False);
            Assert.That(m_localizer.IsFrench(new CultureInfo("fr-CH")), Is.True);
        }

        #endregion Methods
    }
}
