using Microsoft.Owin;
using Owin;
using System.Net;

namespace PrimaryUserWeb
{
    public partial class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            //Force l'utilisation de TLS 1.2 requis par Azure AD
            //ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
            ConfigureAuth(app);
        }
    }
}