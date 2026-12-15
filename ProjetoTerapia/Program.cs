using ProjetoTerapia.Models;
using ProjetoTerapia.Services;

using Microsoft.EntityFrameworkCore;

using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.RateLimiting;

using System.Threading.RateLimiting;

using Microsoft.AspNetCore.HttpOverrides;

var builder = WebApplication.CreateBuilder(args);


// =============================================================
// SERVIÇOS
// =============================================================

builder.Services.AddScoped<EmailService>();

builder.Services.AddScoped<PagamentoPlanoAnualService>();


// =============================================================
// BANCO DE DADOS
// =============================================================

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection"),
        sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(10),
                errorNumbersToAdd: null
            );

            sqlOptions.CommandTimeout(60);
        }));


// =============================================================
// SESSÃO
// =============================================================

builder.Services.AddSession(options =>
{
    options.IdleTimeout =
        TimeSpan.FromDays(30);

    options.Cookie.Name =
        ".AlinhaVida.Session";

    options.Cookie.HttpOnly =
        true;

    options.Cookie.IsEssential =
        true;

    options.Cookie.SameSite =
        SameSiteMode.Lax;

    options.Cookie.SecurePolicy =
        CookieSecurePolicy.Always;
});


// =============================================================
// AUTENTICAÇÃO
// =============================================================

builder.Services
    .AddAuthentication(options =>
    {
        /*
         * O cookie é o esquema padrão.
         *
         * Depois que o Google autenticar,
         * ele gravará os dados neste cookie.
         */
        options.DefaultScheme =
            CookieAuthenticationDefaults
                .AuthenticationScheme;


        /*
         * Challenge() manda para o Google.
         */
        options.DefaultChallengeScheme =
            GoogleDefaults
                .AuthenticationScheme;
    })


    // =========================================================
    // COOKIE
    // =========================================================

    .AddCookie(
        CookieAuthenticationDefaults.AuthenticationScheme,
        options =>
        {
            options.Cookie.Name =
                ".AlinhaVida.Authentication";

            options.Cookie.HttpOnly =
                true;

            options.Cookie.IsEssential =
                true;

            options.Cookie.SecurePolicy =
                CookieSecurePolicy.Always;

            options.Cookie.SameSite =
                SameSiteMode.Lax;

            options.ExpireTimeSpan =
                TimeSpan.FromHours(8);

            options.SlidingExpiration =
                true;
        })


    // =========================================================
    // GOOGLE
    // =========================================================

    .AddGoogle(options =>
    {
        options.ClientId =
            builder.Configuration[
                "Authentication:GoogleAuth:ClientId"
            ]!;


        options.ClientSecret =
            builder.Configuration[
                "Authentication:GoogleAuth:ClientSecret"
            ]!;


        /*
         * IMPORTANTE:
         *
         * Depois que o Google autenticar,
         * grava o usuário no cookie padrão.
         */
        options.SignInScheme =
            CookieAuthenticationDefaults
                .AuthenticationScheme;


        /*
         * URL utilizada pelo middleware.
         */
        options.CallbackPath =
            "/signin-google";


        /*
         * Precisamos do email.
         */
        options.Scope.Add(
            "email"
        );


        options.SaveTokens =
            true;


        options.CorrelationCookie.HttpOnly =
            true;

        options.CorrelationCookie.IsEssential =
            true;

        options.CorrelationCookie.SameSite =
            SameSiteMode.Lax;

        options.CorrelationCookie.SecurePolicy =
            CookieSecurePolicy.Always;
    });


// =============================================================
// RATE LIMITING
// =============================================================

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode =
        StatusCodes.Status429TooManyRequests;


    options.AddPolicy(
        "admin-login",
        httpContext =>
        {
            var enderecoIp =
                httpContext.Connection
                    .RemoteIpAddress?
                    .ToString()
                ??
                "desconhecido";


            return RateLimitPartition
                .GetFixedWindowLimiter(
                    partitionKey:
                        enderecoIp,

                    factory:
                        _ =>
                            new FixedWindowRateLimiterOptions
                            {
                                PermitLimit =
                                    20,

                                Window =
                                    TimeSpan
                                        .FromMinutes(1),

                                QueueLimit =
                                    0,

                                QueueProcessingOrder =
                                    QueueProcessingOrder
                                        .OldestFirst,

                                AutoReplenishment =
                                    true
                            });
        });
});


// =============================================================
// RAZOR / CONTROLLERS / HTTP
// =============================================================

builder.Services.AddRazorPages();

builder.Services.AddControllers();

builder.Services.AddHttpClient();

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor |
        ForwardedHeaders.XForwardedProto |
        ForwardedHeaders.XForwardedHost;

    /*
     * Ambiente local com ngrok.
     * Limpamos as listas para aceitar
     * os cabeçalhos enviados pelo proxy.
     *
     * Use isso somente no ambiente local/de teste.
     */
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
});


var app =
    builder.Build();

app.UseForwardedHeaders();


// =============================================================
// TRATAMENTO DE ERROS
// =============================================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler(
        "/Error"
    );

    app.UseHsts();
}


// =============================================================
// CABEÇALHOS DE SEGURANÇA
// =============================================================

app.Use(
    async (
        context,
        next) =>
    {
        context.Response.Headers[
            "X-Content-Type-Options"
        ] =
            "nosniff";


        context.Response.Headers[
            "X-Frame-Options"
        ] =
            "DENY";


        context.Response.Headers[
            "Referrer-Policy"
        ] =
            "strict-origin-when-cross-origin";


        await next();
    });


// =============================================================
// MIDDLEWARES
// =============================================================

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseRateLimiter();

app.UseSession();


/*
 * MUITO IMPORTANTE:
 *
 * UseAuthentication precisa acontecer
 * antes de UseAuthorization e antes
 * das Razor Pages serem executadas.
 */
app.UseAuthentication();

app.UseAuthorization();


// =============================================================
// REDIRECIONAMENTO DA URL ANTIGA
// =============================================================

app.MapGet(
    "/Teste",
    context =>
    {
        context.Response.Redirect(
            "/",
            permanent: false
        );

        return Task.CompletedTask;
    });


// =============================================================
// RAZOR PAGES / CONTROLLERS
// =============================================================

app.MapRazorPages();

app.MapControllers();


// =============================================================
// RUN
// =============================================================

app.Run();