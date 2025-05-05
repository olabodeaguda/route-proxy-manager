namespace OnnexRouterProvider.Models
{
    public class Pageable<T>(List<T> data, int totalItems, int pageNumber, int pageSize)
    {
        public int TotalItems { get; set; } = totalItems;
        public int PageSize { get; set; } = pageSize;
        public int CurrentPage { get; set; } = pageNumber;
        public int TotalPages { get; set; } = (int)Math.Ceiling(totalItems / (double)pageSize);
        public List<T> Data { get; set; } = data;
        public static Pageable<T> Empty
        {
            get
            {
                return new Pageable<T>([], 0, 1, 10);
            }
        }

        public static Pageable<T> Create(List<T> data, int totalItems, int pageNumber, int pageSize)
        {
            return new Pageable<T>(data, totalItems, pageNumber, pageSize);
        }
    }
}
