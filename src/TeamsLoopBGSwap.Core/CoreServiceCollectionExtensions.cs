using System.IO.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using TeamsLoopBGSwap.Core.Abstractions;
using TeamsLoopBGSwap.Core.Infrastructure;
using TeamsLoopBGSwap.Core.Repositories;
using TeamsLoopBGSwap.Core.Services.Backups;
using TeamsLoopBGSwap.Core.Services.Ffmpeg;
using TeamsLoopBGSwap.Core.Services.Media;
using TeamsLoopBGSwap.Core.Services.Settings;
using TeamsLoopBGSwap.Core.Services.Teams;

namespace TeamsLoopBGSwap.Core;

public static class CoreServiceCollectionExtensions
{
    public static IServiceCollection AddTeamsLoopBGSwapCore(this IServiceCollection services)
    {
        services.AddSingleton<IFileSystem, FileSystem>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ISystemEnvironment, SystemEnvironment>();
        services.AddSingleton<IAppPaths>(provider => AppPaths.For(provider.GetRequiredService<ISystemEnvironment>()));
        services.AddSingleton<IProcessRunner, CliProcessRunner>();
        services.AddSingleton<IVisibleConsoleRunner, VisibleConsoleRunner>();
        services.AddSingleton<IFileHasher, Sha256FileHasher>();
        services.AddSingleton<ISafeFileWriter, SafeFileWriter>();

        services.AddSingleton<ISettingsRepository, JsonSettingsRepository>();
        services.AddSingleton<IBackupRepository, JsonBackupRepository>();
        services.AddSingleton<ITeamsBackgroundRepository, TeamsBackgroundRepository>();

        services.AddSingleton<ISettingsService, SettingsService>();
        services.AddSingleton<ITeamsLocator, TeamsLocator>();
        services.AddSingleton<IFfmpegLocator, FfmpegLocator>();
        services.AddSingleton<IFfmpegService, FfmpegService>();
        services.AddSingleton<IFfmpegInstaller, WingetFfmpegInstaller>();
        services.AddSingleton<IMediaProbe, FfprobeMediaProbe>();
        services.AddSingleton<IConversionPlanner, ConversionPlanner>();
        services.AddSingleton<IMediaConverter, FfmpegMediaConverter>();
        services.AddSingleton<IMediaPreparationService, MediaPreparationService>();
        services.AddSingleton<IThumbnailService, FfmpegThumbnailService>();
        services.AddSingleton<IPreviewCopyService, PreviewCopyService>();
        services.AddSingleton<IPreviewAnimationService, FfmpegPreviewAnimationService>();
        services.AddSingleton<IBackupService, BackupService>();
        services.AddSingleton<IBackgroundSwapService, BackgroundSwapService>();
        return services;
    }
}
