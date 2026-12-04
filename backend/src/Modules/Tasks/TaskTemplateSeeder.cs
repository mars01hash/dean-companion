using System.Text.Json;
using System.Text.Json.Serialization;
using DeenCompanion.Domain.Tasks;
using DeenCompanion.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DeenCompanion.Modules.Tasks;

/// <summary>
/// Loads task templates from <c>database/seed/task-templates.json</c> (copied to
/// <c>Seed/</c> next to the binaries) and upserts them by key. A template is
/// only changed when the file has a higher version, so reviewed content is
/// versioned and traceable. Templates are never deleted (retire them instead).
/// </summary>
public static class TaskTemplateSeeder
{
    public static string DefaultPath => Path.Combine(AppContext.BaseDirectory, "Seed", "task-templates.json");

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static IReadOnlyList<TaskTemplateDefinition> Load(string path)
    {
        using var stream = File.OpenRead(path);
        var file = JsonSerializer.Deserialize<SeedFile>(stream, Json)
            ?? throw new InvalidOperationException($"Task template file '{path}' is empty.");
        var duplicates = file.Templates.GroupBy(t => t.Key).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        if (duplicates.Count > 0)
        {
            throw new InvalidOperationException($"Duplicate template keys: {string.Join(", ", duplicates)}");
        }

        return file.Templates;
    }

    /// <summary>Returns the number of templates created or updated.</summary>
    public static async Task<int> SeedAsync(AppDbContext db, TimeProvider time, string? path = null, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(time);
        var definitions = Load(path ?? DefaultPath);
        var existing = await db.TaskTemplates.Include(t => t.Translations).ToDictionaryAsync(t => t.Key, ct);
        var now = time.GetUtcNow();
        var changed = 0;

        foreach (var definition in definitions)
        {
            if (!existing.TryGetValue(definition.Key, out var template))
            {
                template = new TaskTemplate(definition.Key, now);
                db.TaskTemplates.Add(template);
            }

            if (template.ApplyVersion(definition, now))
            {
                changed++;
            }
        }

        await db.SaveChangesAsync(ct);
        return changed;
    }

    private sealed record SeedFile(IReadOnlyList<TaskTemplateDefinition> Templates);
}
