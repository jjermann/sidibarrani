using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace SidiBarrani.Server.Http;

/// <summary>Who sends a request: a random id in a cookie that no script can read and no view contains. No account.</summary>
public readonly record struct Person(Guid Id)
{
    private const string CookieName = "sidibarrani";

    public static ValueTask<Person> BindAsync(HttpContext context)
    {
        if (Guid.TryParse(context.Request.Cookies[CookieName], out Guid known))
        {
            return ValueTask.FromResult(new Person(known));
        }

        Person person = new(Guid.NewGuid());
        context.Response.Cookies.Append(
            CookieName,
            person.Id.ToString(),
            new CookieOptions
            {
                HttpOnly = true,
                IsEssential = true,
                SameSite = SameSiteMode.Lax,
                Secure = context.Request.IsHttps,
                MaxAge = TimeSpan.FromDays(365),
            });

        return ValueTask.FromResult(person);
    }
}
