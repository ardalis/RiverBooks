namespace RiverBooks.Reporting.Integrations;

public interface IOrderIngestionService
{
  Task AddOrUpdateMonthlyBookSalesAsync(BookSale sale);
}
