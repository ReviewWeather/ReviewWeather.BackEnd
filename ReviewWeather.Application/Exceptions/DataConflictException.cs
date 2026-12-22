namespace ReviewWeather.Application.Exceptions;

/// <summary>
/// The same data was saved twice, e.g. two syncs of one repository running at the same time.
/// </summary>
public class DataConflictException(Exception innerException)
    : Exception("The data was already saved by another request.", innerException);
