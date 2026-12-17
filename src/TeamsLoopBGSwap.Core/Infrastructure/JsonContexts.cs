using System.Text.Json.Serialization;
using TeamsLoopBGSwap.Core.Models;
using TeamsLoopBGSwap.Core.Repositories;
using TeamsLoopBGSwap.Core.Services.Media;

namespace TeamsLoopBGSwap.Core.Infrastructure;

[JsonSourceGenerationOptions(
    WriteIndented = true,
    UseStringEnumConverter = true,
    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull)]
[JsonSerializable(typeof(AppSettings))]
[JsonSerializable(typeof(BackupManifest))]
internal sealed partial class CoreJsonContext : JsonSerializerContext;

[JsonSourceGenerationOptions(
    PropertyNamingPolicy = JsonKnownNamingPolicy.SnakeCaseLower,
    NumberHandling = JsonNumberHandling.AllowReadingFromString)]
[JsonSerializable(typeof(FfprobeOutput))]
internal sealed partial class FfprobeJsonContext : JsonSerializerContext;
