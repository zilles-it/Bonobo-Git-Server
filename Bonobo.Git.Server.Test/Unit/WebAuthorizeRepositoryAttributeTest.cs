using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Globalization;
using System.Web.Mvc;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Bonobo.Git.Server.Test.Unit
{
    [TestClass]
    public class WebAuthorizeRepositoryAttributeTest
    {
        private static readonly Guid CheckedRepo = Guid.NewGuid();
        private static readonly Guid OtherRepo = Guid.NewGuid();

        // Same order as MVC: form data comes before route data
        private static IValueProvider Providers(NameValueCollection form)
        {
            var route = new Dictionary<string, object> { { "id", CheckedRepo.ToString() } };
            return new ValueProviderCollection
            {
                new NameValueCollectionValueProvider(form, CultureInfo.InvariantCulture),
                new DictionaryValueProvider<object>(route, CultureInfo.InvariantCulture),
            };
        }

        [TestMethod]
        public void RouteIdOnlyIsAccepted()
        {
            Assert.IsTrue(WebAuthorizeRepositoryAttribute.BoundIdMatchesRouteId(Providers(new NameValueCollection()), CheckedRepo));
        }

        [TestMethod]
        public void PostedIdEqualToRouteIdIsAccepted()
        {
            var form = new NameValueCollection { { "Id", CheckedRepo.ToString() } };
            Assert.IsTrue(WebAuthorizeRepositoryAttribute.BoundIdMatchesRouteId(Providers(form), CheckedRepo));
        }

        [TestMethod]
        public void PostedIdOfOtherRepositoryIsRejected()
        {
            var form = new NameValueCollection { { "Id", OtherRepo.ToString() } };
            Assert.IsFalse(WebAuthorizeRepositoryAttribute.BoundIdMatchesRouteId(Providers(form), CheckedRepo));
        }

        [TestMethod]
        public void PostedIdIsMatchedCaseInsensitively()
        {
            var form = new NameValueCollection { { "ID", OtherRepo.ToString() } };
            Assert.IsFalse(WebAuthorizeRepositoryAttribute.BoundIdMatchesRouteId(Providers(form), CheckedRepo));
        }

        [TestMethod]
        public void SeveralPostedIdsMustAllMatch()
        {
            var form = new NameValueCollection { { "Id", CheckedRepo.ToString() }, { "Id", OtherRepo.ToString() } };
            Assert.IsFalse(WebAuthorizeRepositoryAttribute.BoundIdMatchesRouteId(Providers(form), CheckedRepo));
        }

        [TestMethod]
        public void UnparsablePostedIdIsRejected()
        {
            var form = new NameValueCollection { { "Id", "not-a-guid" } };
            Assert.IsFalse(WebAuthorizeRepositoryAttribute.BoundIdMatchesRouteId(Providers(form), CheckedRepo));
        }
    }
}
