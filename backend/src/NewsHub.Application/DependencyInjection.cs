using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using NewsHub.Application.Common.Behaviors;
using NewsHub.Application.Common.Interfaces;
using NewsHub.Application.Features.Comments.Services;
using NewsHub.Application.Features.Tags.Services;

namespace NewsHub.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        // Đăng ký MediatR và Pipeline Behaviors
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(assembly);
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(LoggingBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(TransactionBehavior<,>));
        });

        // Đăng ký toàn bộ FluentValidation Validators trong Application assembly
        services.AddValidatorsFromAssembly(assembly);

        // Đăng ký các domain/application services dùng chung giữa các features
        services.AddScoped<ITagSyncService, TagSyncService>();
        services.AddSingleton<ICommentProfanityFilter, CommentProfanityFilter>();

        return services;
    }
}
