using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Linq.Expressions;

namespace Apex.Repositories
{
    public class Repository<T> : IRepository<T> where T : class
    {
        protected readonly ApexDbContext Context;
        protected readonly DbSet<T> DbSet;

        public Repository(ApexDbContext context)
        {
            Context = context;
            DbSet = context.Set<T>();
        }

        public virtual T GetById(Guid id)
        {
            return DbSet.Find(id);
        }

        public virtual IEnumerable<T> GetAll()
        {
            return DbSet.ToList();
        }

        public virtual IEnumerable<T> Find(Expression<Func<T, bool>> predicate)
        {
            return DbSet.Where(predicate).ToList();
        }

        public virtual void Add(T entity)
        {
            DbSet.Add(entity);
        }

        public virtual void Update(T entity)
        {
            Context.Entry(entity).State = EntityState.Modified;
        }

        public virtual void Remove(T entity)
        {
            DbSet.Remove(entity);
        }

        public int SaveChanges()
        {
            return Context.SaveChanges();
        }
    }
}
