using System;
using System.Configuration;
using System.IdentityModel;
using System.IdentityModel.Tokens;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Web;
using Microsoft.IdentityModel.Tokens;
using Microsoft.Owin.Security;
using Microsoft.Owin.Security.Cookies;
using Microsoft.Owin.Security.OpenIdConnect;
using Owin;

namespace PrimaryUserWeb
{
    public partial class Startup
    {
        /**
        private static string realm = ConfigurationManager.AppSettings["ida:Wtrealm"];
        private static string APPMetadata = ConfigurationManager.AppSettings["ida:APPMetadata"];
        **/
        private static readonly string aadInstance = EnsureTrailingSlash(ConfigurationManager.AppSettings["ida:AADInstance"]);
        private static readonly string tenantId = ConfigurationManager.AppSettings["ida:TenantId"];
        private static readonly string authority = String.Concat(aadInstance, tenantId, "/v2.0");
        private static readonly string groupID = ConfigurationManager.AppSettings["ida:GroupID"];


        // dynamically return the appropriate value based on the environmenet from Web.Config [Prod/Dev]
        public static string GetSetting(string key)
        {
            string envContext = ConfigurationManager.AppSettings["ida:EnvContext"];
            string fullKey = $"{key}{envContext}"; // e.g., "ida:ClientIdProd"
            return ConfigurationManager.AppSettings[fullKey];
        }


        public void ConfigureAuth(IAppBuilder app)
        {

            string clientId = GetSetting("ida:ClientId");
            string clientSecret = GetSetting("ida:ClientSecret");
            string redirectUri = GetSetting("ida:RedirectUri");

            app.SetDefaultSignInAsAuthenticationType(CookieAuthenticationDefaults.AuthenticationType);
            app.UseCookieAuthentication(new CookieAuthenticationOptions
            {
                CookieName = "PrimaryUserWebAuth",
                CookieSecure = CookieSecureOption.Always,
                SlidingExpiration = true,
                ExpireTimeSpan = TimeSpan.FromHours(1)
            });


            app.UseOpenIdConnectAuthentication(
            new OpenIdConnectAuthenticationOptions
            {
                Authority = authority,
                ClientId = clientId,
                RedirectUri = redirectUri,
                PostLogoutRedirectUri = redirectUri,
                MetadataAddress = $"https://login.microsoftonline.com/{tenantId}/.well-known/openid-configuration?appid={clientId}",
                TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true
                },
                Scope = "openid profile User.Read", // Request offline_access here
                ResponseType = "code id_token", // Request both code and ID token
                Notifications = new OpenIdConnectAuthenticationNotifications
                {
                    // This is triggered after the token is validated
                    SecurityTokenValidated = context =>
                    {

                        var identity = context.AuthenticationTicket.Identity;

                        // Store the access token for later use (e.g., for Graph API calls)
                        //var accessToken = context.ProtocolMessage.AccessToken;
                        //context.OwinContext.Set("access_token", accessToken); 
                        identity.AddClaim(new System.Security.Claims.Claim("access_token", groupID));

                        // Extract group claims from the token
                        var groups = identity.Claims
                            .Where(c => c.Type == "groups")
                            .Select(c => c.Value);

                        // Check if the user is in the required group 
                        var requiredGroupId = groupID;


                        if (!groups.Contains(requiredGroupId))
                        {
                            // Reject authentication if the user is not in the required group
                            context.HandleResponse();
                            context.Response.Redirect("/Error?message=Access denied. You are not in the required group.");
                            return Task.CompletedTask;
                        }

                        // Optionally add the group as a claim for use in your app
                        identity.AddClaim(new System.Security.Claims.Claim("userGroup", requiredGroupId));




                        return Task.CompletedTask;
                    }
                }
            });


        }

        private static string EnsureTrailingSlash(string value)
        {
            if (value == null)
            {
                value = string.Empty;
            }

            if (!value.EndsWith("/", StringComparison.Ordinal))
            {
                return value + "/";
            }

            return value;
        }


    }
}