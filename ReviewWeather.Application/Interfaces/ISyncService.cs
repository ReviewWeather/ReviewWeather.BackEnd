using ReviewWeather.Application.Results;

namespace ReviewWeather.Application.Interfaces
{
    public interface ISyncService
    {
        public Task<SyncResult> SyncRepositoryAsync(long id);
    }
}
