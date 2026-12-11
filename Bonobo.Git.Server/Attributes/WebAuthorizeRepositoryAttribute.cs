using Bonobo.Git.Server.Security;
using System;
using System.Globalization;
using System.Linq;
using System.Web.Mvc;
using Unity;

namespace Bonobo.Git.Server
{
    public class WebAuthorizeRepositoryAttribute : WebAuthorizeAttribute
    {
        [Dependency]
        public IRepositoryPermissionService RepositoryPermissionService { get; set; }

        public bool RequiresRepositoryAdministrator { get; set; }

        public override void OnAuthorization(AuthorizationContext filterContext)
        {
            base.OnAuthorization(filterContext);

            if (!(filterContext.Result is HttpUnauthorizedResult))
            {
                Guid repoId;
                var urlhelper = new UrlHelper(filterContext.RequestContext);
                if (Guid.TryParse(filterContext.Controller.ControllerContext.RouteData.Values["id"].ToString(), out repoId))
                {
                    // The permission check uses the id from the route, but model binding takes "id" from
                    // the first value provider that has it (form data wins over route data). Reject requests
                    // where those differ, otherwise an action would run against a repository that was never checked.
                    if (!BoundIdMatchesRouteId(filterContext.Controller.ValueProvider, repoId))
                    {
                        filterContext.Result = new RedirectResult(urlhelper.Action("Unauthorized", "Home"));
                        return;
                    }

                    Guid userId = filterContext.HttpContext.User.Id();

                    var requiredAccess = RequiresRepositoryAdministrator
                        ? RepositoryAccessLevel.Administer
                        : RepositoryAccessLevel.Push;

                    if (RepositoryPermissionService.HasPermission(userId, repoId, requiredAccess))
                    {
                        return;
                    }

                    filterContext.Result = new RedirectResult(urlhelper.Action("Unauthorized", "Home"));
                }
                else
                {
                    var rd = filterContext.RequestContext.RouteData;
                    var action = rd.GetRequiredString("action");
                    var controller = rd.GetRequiredString("controller");
                    if (action.Equals("index", StringComparison.OrdinalIgnoreCase) && controller.Equals("repository", StringComparison.OrdinalIgnoreCase))
                    {
                        filterContext.Result = new RedirectResult(urlhelper.Action("Unauthorized", "Home"));
                    }
                    else
                    {
                        filterContext.Controller.TempData["RepositoryNotFound"] = true;
                        filterContext.Result = new RedirectResult(urlhelper.Action("Index", "Repository"));
                    }
                }
            }
        }

        /// <summary>
        /// Checks that every value model binding could use for "id" is the repository id from the route.
        /// </summary>
        public static bool BoundIdMatchesRouteId(IValueProvider valueProvider, Guid routeRepositoryId)
        {
            var result = valueProvider == null ? null : valueProvider.GetValue("id");
            if (result == null)
            {
                return true;
            }

            var values = result.RawValue as string[]
                ?? new[] { Convert.ToString(result.RawValue, CultureInfo.InvariantCulture) };

            return values.All(value =>
            {
                Guid boundId;
                return Guid.TryParse(value, out boundId) && boundId == routeRepositoryId;
            });
        }
    }
}
