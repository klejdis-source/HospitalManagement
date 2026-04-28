using HospitalManagement.Data;
using HospitalManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace HospitalManagement.GraphQL.Types
{
    public class DoctorDataLoader : BatchDataLoader<Guid, Doctor>
    {
        private readonly IDbContextFactory<HospitalDbContext> _dbFactory;

        public DoctorDataLoader(
            IDbContextFactory<HospitalDbContext> dbFactory,
            IBatchScheduler batchScheduler,
            DataLoaderOptions? options = null)
            : base(batchScheduler, options)
        {
            _dbFactory = dbFactory;
        }

        protected override async Task<IReadOnlyDictionary<Guid, Doctor>> LoadBatchAsync(
            IReadOnlyList<Guid> keys, CancellationToken ct)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            return await db.Doctors
                .Where(d => keys.Contains(d.Id))
                .ToDictionaryAsync(d => d.Id, ct);
        }
    }

    public class PatientDataLoader : BatchDataLoader<Guid, Patient>
    {
        private readonly IDbContextFactory<HospitalDbContext> _dbFactory;

        public PatientDataLoader(
            IDbContextFactory<HospitalDbContext> dbFactory,
            IBatchScheduler batchScheduler,
            DataLoaderOptions? options = null)
            : base(batchScheduler, options)
        {
            _dbFactory = dbFactory;
        }

        protected override async Task<IReadOnlyDictionary<Guid, Patient>> LoadBatchAsync(
            IReadOnlyList<Guid> keys, CancellationToken ct)
        {
            await using var db = await _dbFactory.CreateDbContextAsync(ct);
            return await db.Patients
                .Where(p => keys.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id, ct);
        }
    }
}