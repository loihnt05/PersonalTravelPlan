using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace Ptp.Api.Middleware {
    public sealed class SecurityHeadersMiddleware {
        #region Fields

        private readonly RequestDelegate m_next;

        #endregion Fields

        #region Constructors

        public SecurityHeadersMiddleware(RequestDelegate next) {
            m_next = next;
        }

        #endregion Constructors

        #region Methods

        public async Task InvokeAsync(HttpContext context) {
            context.Response.OnStarting(() => {
                IHeaderDictionary headers = context.Response.Headers;
                headers["X-Frame-Options"] = "DENY";
                headers["X-Content-Type-Options"] = "nosniff";
                headers["Referrer-Policy"] = "no-referrer";
                headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
                headers["Pragma"] = "no-cache";
                return Task.CompletedTask;
            });

            await m_next(context);
        }

        #endregion Methods
    }
}
