using AwesomeAssertions;
using MeetingReminder.Domain.Calendars;
using NUnit.Framework;

namespace MeetingReminder.Domain.Tests.Calendars;

[TestFixture]
public class CalendarNotificationRulesTests
{
    // Convert a local wall-clock time to UTC so tests are machine-timezone-agnostic.
    private static DateTime LocalToUtc(int hour, int minute = 0)
    {
        var local = new DateTime(2025, 6, 10, hour, minute, 0, DateTimeKind.Local);
        return TimeZoneInfo.ConvertTimeToUtc(local, TimeZoneInfo.Local);
    }

    [TestFixture]
    public sealed class NoWindowConfigured : CalendarNotificationRulesTests
    {
        [Test]
        public void BothNull_AlwaysReturnsTrue()
        {
            var rules = new CalendarNotificationRules(null, null, 1);

            rules.IsWithinNotificationWindow(LocalToUtc(2)).Should().BeTrue();
            rules.IsWithinNotificationWindow(LocalToUtc(14)).Should().BeTrue();
            rules.IsWithinNotificationWindow(LocalToUtc(23)).Should().BeTrue();
        }
    }

    [TestFixture]
    public sealed class StandardDaytimeWindow : CalendarNotificationRulesTests
    {
        // 08:00 local to 18:00 local
        private static readonly CalendarNotificationRules Rules = new(
            TimeSpan.FromHours(8),
            TimeSpan.FromHours(18),
            1);

        [Test]
        public void AtWindowStart_ReturnsTrue()
            => Rules.IsWithinNotificationWindow(LocalToUtc(8)).Should().BeTrue();

        [Test]
        public void AtWindowEnd_ReturnsTrue()
            => Rules.IsWithinNotificationWindow(LocalToUtc(18)).Should().BeTrue();

        [Test]
        public void MidAfternoon_ReturnsTrue()
            => Rules.IsWithinNotificationWindow(LocalToUtc(13)).Should().BeTrue();

        [Test]
        public void EarlyMorningBeforeWindow_ReturnsFalse()
            => Rules.IsWithinNotificationWindow(LocalToUtc(6)).Should().BeFalse();

        [Test]
        public void EveningAfterWindow_ReturnsFalse()
            => Rules.IsWithinNotificationWindow(LocalToUtc(19)).Should().BeFalse();

        [Test]
        public void Midnight_ReturnsFalse()
            => Rules.IsWithinNotificationWindow(LocalToUtc(0)).Should().BeFalse();
    }

    [TestFixture]
    public sealed class OvernightWindow : CalendarNotificationRulesTests
    {
        // 22:00 local to 06:00 local (overnight)
        private static readonly CalendarNotificationRules Rules = new(
            TimeSpan.FromHours(22),
            TimeSpan.FromHours(6),
            1);

        [Test]
        public void AtWindowStart_ReturnsTrue()
            => Rules.IsWithinNotificationWindow(LocalToUtc(22)).Should().BeTrue();

        [Test]
        public void Midnight_ReturnsTrue()
            => Rules.IsWithinNotificationWindow(LocalToUtc(0)).Should().BeTrue();

        [Test]
        public void AtWindowEnd_ReturnsTrue()
            => Rules.IsWithinNotificationWindow(LocalToUtc(6)).Should().BeTrue();

        [Test]
        public void MidAfternoon_ReturnsFalse()
            => Rules.IsWithinNotificationWindow(LocalToUtc(14)).Should().BeFalse();
    }

    [TestFixture]
    public sealed class UtcInputIsConvertedToLocal : CalendarNotificationRulesTests
    {
        // A window of 09:00-17:00 local time.
        // A meeting at 13:00 local is INSIDE the window.
        // Its UTC equivalent (13:00 + offset) must also return true,
        // even though the UTC hour itself may be outside 09-17.
        [Test]
        public void UtcTimeCorrespondingToLocalAfternoon_IsInsideWindow()
        {
            var rules = new CalendarNotificationRules(
                TimeSpan.FromHours(9),
                TimeSpan.FromHours(17),
                1);

            // 13:00 local expressed as UTC — must be inside window
            var utcTime = LocalToUtc(13);
            rules.IsWithinNotificationWindow(utcTime).Should().BeTrue();
        }

        [Test]
        public void UtcTimeCorrespondingToLocalEvening_IsOutsideWindow()
        {
            var rules = new CalendarNotificationRules(
                TimeSpan.FromHours(9),
                TimeSpan.FromHours(17),
                1);

            // 19:00 local expressed as UTC — must be outside window
            var utcTime = LocalToUtc(19);
            rules.IsWithinNotificationWindow(utcTime).Should().BeFalse();
        }
    }
}
