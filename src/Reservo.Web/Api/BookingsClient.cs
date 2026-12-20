using System.Globalization;
using Reservo.Contracts;

namespace Reservo.Web.Api;

public sealed class BookingsClient(HttpClient http, IHttpContextAccessor contexts)
    : ApiClientBase(http, contexts)
{
    public Task<List<BookingResponse>> GetMineAsync(CancellationToken ct) =>
        GetAsync<List<BookingResponse>>("/api/bookings/mine", authenticated: true, ct);

    public Task<ApiResult<BookingResponse>> CreateAsync(CreateBookingRequest request, CancellationToken ct) =>
        SendAsync<BookingResponse>(HttpMethod.Post, "/api/bookings", request, ct);

    public Task<ApiResult<object>> CancelAsync(int id, CancellationToken ct) =>
        SendAsync<object>(HttpMethod.Delete, $"/api/bookings/{id}", null, ct);

    public Task<List<BookingResponse>> GetAllAsync(DateOnly from, DateOnly to, bool includeCancelled, CancellationToken ct) =>
        GetAsync<List<BookingResponse>>(
            $"/api/bookings?from={Format(from)}&to={Format(to)}&includeCancelled={(includeCancelled ? "true" : "false")}",
            authenticated: true, ct);

    public Task<List<RoomOccupancyResponse>> GetOccupancyAsync(DateOnly from, DateOnly to, CancellationToken ct) =>
        GetAsync<List<RoomOccupancyResponse>>(
            $"/api/stats/occupancy?from={Format(from)}&to={Format(to)}",
            authenticated: true, ct);

    private static string Format(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
