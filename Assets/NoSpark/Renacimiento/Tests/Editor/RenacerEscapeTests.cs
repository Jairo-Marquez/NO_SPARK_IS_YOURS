using NUnit.Framework;

namespace NoSpark.Renacimiento.Tests
{
    public sealed class RenacerEscapeTests
    {
        [Test]
        public void IdleIsCaughtAndResetClearsOnlyTheEscape()
        {
            var escape = new RenacerEscape(new TestPhysics());
            for (int i=0;i<500;i++) escape.Step(.02f,V.zero);
            Assert.That(escape.Caught,Is.True);
            Assert.That(escape.Reached,Is.False);
            escape.Step(.02f,V.right);
            Assert.That(escape.Position,Is.EqualTo(V.zero));
            escape.Reset();
            Assert.That(escape.Elapsed,Is.Zero);
            Assert.That(escape.Caught,Is.False);
            Assert.That(escape.Threat,Is.EqualTo(-10));
        }

        [Test]
        public void SustainedMovementReachesTheGateAndStopsTheChase()
        {
            var escape = new RenacerEscape(new TestPhysics());
            for (int i=0;i<1500;i++) escape.Step(.02f,new V(3,0));
            Assert.That(escape.Reached,Is.True);
            Assert.That(escape.Caught,Is.False);
            Assert.That(escape.Position.x,Is.InRange(RenacerEscape.Gate,RenacerEscape.Gate+.10f));
            Assert.That(escape.Elapsed,Is.InRange(21f,21.20f));
        }
    }
}
