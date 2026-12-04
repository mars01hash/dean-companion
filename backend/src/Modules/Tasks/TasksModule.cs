using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace DeenCompanion.Modules.Tasks;

public static class TasksModule
{
    public static IServiceCollection AddTasksModule(this IServiceCollection services)
    {
        services.AddScoped<TaskService>();
        services.AddValidatorsFromAssemblyContaining<CompleteTaskRequestValidator>(includeInternalTypes: true);
        return services;
    }
}
