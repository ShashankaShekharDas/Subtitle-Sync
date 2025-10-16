using AutoSubtitleSync.Helpers;

namespace AutoSubtitleSync.Tests.Helpers
{
    public class ConstantsTest
    {
        [Test]
        public void AssertThatConstantsParsesTheFieldsFromAppConfigCorrectly()
        {
            Assert.That(Constants.BaseMediaDirectory, Is.EqualTo("/database"));
            Assert.That(Constants.ElasticUri, Is.EqualTo("http://1.2.3.4:5678"));
            Assert.That(Constants.PostgresUri, Is.EqualTo("Host=5.6.7.8:1234;Username=user;Password=password;Database=db"));
            Assert.That(Constants.Parallelism, Is.EqualTo("12"));
        }
    }
}