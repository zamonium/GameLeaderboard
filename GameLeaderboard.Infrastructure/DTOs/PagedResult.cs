namespace GameLeaderboard.Infrastructure.DTOs;

public class PagedResult<T>
{
    public IEnumerable<T> Items {get; set;} = new List<T>();
    public int TotalCount {get; set;}
    public int Page {get; set;}
    public int PageSize {get; set;}
    public int TotalPages { get; set; }

    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;
}
