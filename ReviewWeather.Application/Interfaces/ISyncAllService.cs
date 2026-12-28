using ReviewWeather.Application.Results;

namespace ReviewWeather.Application.Interfaces
{
    public interface ISyncAllService
    {
        Task<SyncAllResult> SyncAllAsync();
    }
}
