using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AspDeck.Ingredient;

/// <summary>
/// Work an app repeats after a fixed pause.
/// </summary>
public sealed class Cycle(string name, Func<Task> work, double pauseSeconds, IOptional<ILogger<Cycle>> logger) :
    IngredientEnvelope(
        new AsIngredient(
            builder =>
            {
                var cycle = new RepeatingBackgroundService(name, work, pauseSeconds, logger);
                builder.Services.AddHostedService(_ => cycle);
                return (WebApplicationBuilder)builder;
            }
        )
    )
{
    /// <summary>
    /// Cycle without a log.
    /// </summary>
    public Cycle(
        string name, 
        Func<Task> work, 
        int pauseSeconds
    ) : this(
        name, work, pauseSeconds, new OptEmpty<ILogger<Cycle>>()
    )
    { }
    
    /// <summary>
    /// Cycle that logs each run and each failure.
    /// </summary>
    public Cycle(
        string name, 
        Func<Task> work, 
        double pauseSeconds,
        ILogger<Cycle> logger) : this(
        name, work, pauseSeconds, new OptFull<ILogger<Cycle>>(logger)
    )
    { }
    
    internal sealed class RepeatingBackgroundService : BackgroundService
    {
        private readonly string name;
        private readonly Func<Task> work;
        private readonly IOptional<ILogger<Cycle>> logger;
        private readonly TimeSpan pause;

        internal RepeatingBackgroundService(string name, Func<Task> work, double pauseSeconds, IOptional<ILogger<Cycle>> logger)
        {
            this.name = name;
            this.work = work;
            this.logger = logger;
            this.pause = TimeSpan.FromSeconds(pauseSeconds);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                logger.IfHas(presentLogger => presentLogger.LogInformation($"{name} running at: {DateTimeOffset.Now}"));
                try
                {
                    await work();
                }catch(Exception exception)
                {
                    logger.IfHas(presentLogger => presentLogger.LogError($"Error executing {this.name}: {exception.Message}\r\n{exception.StackTrace}"));
                }
                await Task.Delay(pause, stoppingToken);
            }
        }
    }
}