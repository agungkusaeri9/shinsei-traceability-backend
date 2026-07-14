using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ShinseiTraceabilitySystemApi.Application.Interfaces.Repositories;
using ShinseiTraceabilitySystemApi.Domain.Entites;

namespace ShinseiTraceabilitySystemApi.Infrastructure.Persistance.Repositories
{
    public class WhStockInRepository : GenericRepository<WhStockIn>, IWhStockInRepository
    {
        public WhStockInRepository(AppDbContext context) : base(context) { }
    }
}
