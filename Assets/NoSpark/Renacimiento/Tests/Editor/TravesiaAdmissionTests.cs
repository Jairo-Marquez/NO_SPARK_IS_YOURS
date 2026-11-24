using NUnit.Framework;
using NoSpark.Renacimiento.Unity;
namespace NoSpark.Renacimiento.Tests {
 public sealed class TravesiaAdmissionTests {
  [Test]public void ExactPlayerProductRetainsExpansionAndRejectsForeignProducts(){Assert.IsTrue(ExpansionReview.IsEdition(TravesiaReview.Product),"Player composition must retain contextual controls through the Expansion admission branch");Assert.IsTrue(ExpansionReview.IsEdition(UmbralReview.Product));Assert.IsFalse(ExpansionReview.IsEdition(TravesiaReview.Product+"-foreign"));Assert.IsFalse(ExpansionReview.IsEdition(null));}
 }
}
