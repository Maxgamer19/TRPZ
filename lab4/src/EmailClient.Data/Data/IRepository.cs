namespace EmailClient.Data;

/// <summary>Загальний інтерфейс шаблону Repository для CRUD-операцій.</summary>
public interface IRepository<T>
{
    T? GetById(int id);
    IEnumerable<T> GetAll();
    int Add(T entity);
    void Update(T entity);
    void Delete(int id);
}
