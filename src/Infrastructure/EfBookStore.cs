using Core.Abstractions;
using Core.Domain;
using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class EfBookStore(AppDbContext db) : IBookStore
{
    // Перетворення з бази даних у доменний об'єкт (через фабричний метод, щоб перевірити інваріанти)
    private static BookCopy ToDomain(BookRow row) =>
        BookCopy.Create(row.Id, row.Isbn, row.Title, row.Year);

    // Перетворення з доменного об'єкта в базу даних
    private static BookRow ToRow(BookCopy book) => new()
    {
        Id = book.Id,
        Isbn = book.Isbn,
        Title = book.Title,
        Year = book.Year
    };

    public IReadOnlyList<BookCopy> List() =>
        db.Books.AsNoTracking().OrderBy(x => x.Title).AsEnumerable().Select(ToDomain).ToList();

    public BookCopy? GetById(string id) =>
        db.Books.AsNoTracking().SingleOrDefault(x => x.Id == id) is { } row
            ? ToDomain(row) : null;

    public void Add(BookCopy item)
    {
        db.Books.Add(ToRow(item));
        db.SaveChanges();
    }

    public void Update(BookCopy item)
    {
        var row = db.Books.Single(x => x.Id == item.Id);
        row.Isbn = item.Isbn;
        row.Title = item.Title;
        row.Year = item.Year;
        db.SaveChanges();
    }

    public bool Remove(string id)
    {
        var row = db.Books.SingleOrDefault(x => x.Id == id);
        if (row is null) return false;
        db.Books.Remove(row);
        db.SaveChanges();
        return true;
    }

    public IReadOnlyList<BookCopy> Find(Func<BookCopy, bool> predicate) =>
        List().Where(predicate).ToList();
}