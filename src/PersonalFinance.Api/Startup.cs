using System;
using System.IO;
using System.Linq;
using System.Net.Http.Formatting;
using System.Web.Http;
using System.Web.Http.Cors;
using System.Web.Http.Description;
using System.Web.Http.ExceptionHandling;
using Autofac;
using Autofac.Integration.WebApi;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Serialization;
using Owin;
using PersonalFinance.Api.Configuration;
using PersonalFinance.Api.Errors;
using PersonalFinance.Api.Infrastructure;
using PersonalFinance.BAL.Infrastructure;
using PersonalFinance.BAL.Services;
using PersonalFinance.DAL.Infrastructure;
using PersonalFinance.Entities.Interfaces;
using Swashbuckle.Application;
using Swashbuckle.Swagger;

namespace PersonalFinance.Api
{
    /// <summary>OWIN entry point: builds the Web API pipeline.</summary>
    public class Startup
    {
        /// <summary>Called by WebApp.Start / IIS (Microsoft.Owin.Host.SystemWeb).</summary>
        public void Configuration(IAppBuilder app)
        {
            Configure(app, ApiSettings.Load());
        }

        /// <param name="app">OWIN pipeline.</param>
        /// <param name="settings">Runtime settings.</param>
        /// <param name="overrides">Lets tests replace registrations (e.g. services with mocks).</param>
        public static HttpConfiguration Configure(IAppBuilder app, ApiSettings settings,
            Action<ContainerBuilder> overrides = null)
        {
            var config = new HttpConfiguration();

            config.MapHttpAttributeRoutes();
            ConfigureJson(config);
            ConfigureErrors(config);
            ConfigureCors(config, settings);
            ConfigureSwagger(config);

            config.DependencyResolver = new AutofacWebApiDependencyResolver(BuildContainer(settings, overrides));
            config.EnsureInitialized();

            app.UseWebApi(config);
            return config;
        }

        internal static IContainer BuildContainer(ApiSettings settings, Action<ContainerBuilder> overrides)
        {
            var builder = new ContainerBuilder();

            builder.RegisterApiControllers(typeof(Startup).Assembly);
            builder.RegisterInstance(settings);
            builder.RegisterType<SystemClock>().As<IClock>().SingleInstance();

            // DAL: created lazily, so a missing connection string only fails when the database is used
            builder.Register(_ => new OracleConnectionFactory(settings.ConnectionString))
                   .As<IConnectionFactory>().SingleInstance();
            builder.RegisterType<OracleUnitOfWorkFactory>().As<IUnitOfWorkFactory>().SingleInstance();

            // BAL: services and calculators are stateless
            builder.RegisterAssemblyTypes(typeof(AccountService).Assembly)
                   .Where(t => t.Name.EndsWith("Service") || t.Name.EndsWith("Calculator"))
                   .AsImplementedInterfaces()
                   .SingleInstance();

            builder.RegisterType<DevelopmentUserResolver>().As<IUserResolver>().SingleInstance();

            overrides?.Invoke(builder);
            return builder.Build();
        }

        private static void ConfigureJson(HttpConfiguration config)
        {
            // JSON only: camelCase properties, enums as strings ("CreditCard"), ISO dates
            config.Formatters.Remove(config.Formatters.XmlFormatter);

            var json = config.Formatters.JsonFormatter.SerializerSettings;
            json.ContractResolver = new CamelCasePropertyNamesContractResolver();
            json.Converters.Add(new StringEnumConverter());
            json.DateTimeZoneHandling = DateTimeZoneHandling.Unspecified;
            json.NullValueHandling = NullValueHandling.Include;
        }

        private static void ConfigureErrors(HttpConfiguration config)
        {
            config.Filters.Add(new ApiExceptionFilterAttribute());
            config.Filters.Add(new ValidateModelStateAttribute());
            config.Services.Replace(typeof(IExceptionHandler), new GlobalExceptionHandler());
            config.Services.Add(typeof(IExceptionLogger), new TraceExceptionLogger());
            config.MessageHandlers.Add(new NotFoundHandler());
            config.IncludeErrorDetailPolicy = IncludeErrorDetailPolicy.Never;
        }

        private static void ConfigureCors(HttpConfiguration config, ApiSettings settings)
        {
            if (settings.CorsOrigins == null || settings.CorsOrigins.Length == 0) return;

            var cors = new EnableCorsAttribute(
                origins: string.Join(",", settings.CorsOrigins),
                headers: "*",
                methods: "*",
                exposedHeaders: "Location");
            config.EnableCors(cors);
        }

        private static void ConfigureSwagger(HttpConfiguration config)
        {
            config
                .EnableSwagger("swagger/docs/{apiVersion}", c =>
                {
                    c.SingleApiVersion("v1", "Personal Finance Manager API")
                     .Description("Accounts, transactions, budgets, savings goals, reports and deposit calculators. "
                                  + "Errors always use { error: { code, message, traceId } }.");

                    foreach (var xml in new[] { "PersonalFinance.Api.xml", "PersonalFinance.Entities.xml" })
                    {
                        var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, xml);
                        if (File.Exists(path)) c.IncludeXmlComments(path);
                    }

                    c.DescribeAllEnumsAsStrings();
                    c.OperationFilter<UserHeaderOperationFilter>();
                })
                .EnableSwaggerUi("swagger/ui/{*assetPath}");
        }
    }

    /// <summary>Documents the temporary X-User-Id header on every operation that needs a user.</summary>
    internal sealed class UserHeaderOperationFilter : IOperationFilter
    {
        public void Apply(Operation operation, SchemaRegistry schemaRegistry, ApiDescription apiDescription)
        {
            var controller = apiDescription.ActionDescriptor.ControllerDescriptor.ControllerType;
            if (!typeof(Controllers.ApiControllerBase).IsAssignableFrom(controller)) return;

            operation.parameters = operation.parameters ?? new System.Collections.Generic.List<Parameter>();
            if (operation.parameters.Any(p => p.name == DevelopmentUserResolver.UserIdHeader)) return;

            operation.parameters.Add(new Parameter
            {
                name = DevelopmentUserResolver.UserIdHeader,
                @in = "header",
                type = "integer",
                required = false,
                description = "Temporary (until JWT): user id. Empty = demo user."
            });
        }
    }
}
