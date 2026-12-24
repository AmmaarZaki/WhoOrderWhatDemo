using WhoOrderWhat.DataAccess.Common;
using WhoOrderWhat.DataAccess.Customers.Entities;
using WhoOrderWhat.DataAccess.Orders.Entities;
using WhoOrderWhat.DataAccess.Products.Entities;
using WhoOrderWhat.DataAccess.Solutions.Entities;
using WhoOrderWhat.DataAccess.Usage.Entities;
using WhoOrderWhat.DataAccess.Workspaces.Entities;
using WhoOrderWhat.Shared.Exceptions;
using WhoOrderWhat.Shared.Workspaces.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace WhoOrderWhat.DataAccess;

public class AppDbContext : DbContext
{
    public const int MaxRecordsPerType = 200;

    private readonly ICurrentWorkspace _currentWorkspace;

    public AppDbContext(DbContextOptions options, ICurrentWorkspace currentWorkspace) : base(options)
    {
        _currentWorkspace = currentWorkspace;
    }

    public DbSet<OrderEntity> Orders => Set<OrderEntity>();
    public DbSet<CustomerEntity> Customers => Set<CustomerEntity>();
    public DbSet<ProductEntity> Products => Set<ProductEntity>();
    public DbSet<ProductOrderEntity> ProductOrders => Set<ProductOrderEntity>();
    public DbSet<SolutionEntity> Solutions => Set<SolutionEntity>();
    public DbSet<SolutionOrderEntity> SolutionOrders => Set<SolutionOrderEntity>();
    public DbSet<WorkspaceEntity> Workspaces => Set<WorkspaceEntity>();
    public DbSet<ExtractionUsageEntity> ExtractionUsage => Set<ExtractionUsageEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<WorkspaceEntity>(workspace =>
        {
            workspace.ToTable("Workspaces");
            workspace.HasKey(x => x.Id);
            // The purge looks workspaces up by how long they have been idle.
            workspace.HasIndex(x => x.LastSeenAt);
        });

        modelBuilder.Entity<ExtractionUsageEntity>(usage =>
        {
            usage.ToTable("ExtractionUsage");
            usage.HasKey(x => new { x.Day, x.Scope });
            usage.Property(x => x.Scope)
                .HasMaxLength(100);
        });

        modelBuilder.Entity<CustomerEntity>(customer =>
        {
            customer.ToTable("Customers");
            customer.HasKey(x => x.Id);
            customer.Property(x => x.Id)
                .ValueGeneratedOnAdd();
            customer.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(200);
            customer.Property(x => x.Email)
                .HasMaxLength(200);
            customer.Property(x => x.Phone)
                .HasMaxLength(20);
            customer.Property(x => x.Address)
                .HasMaxLength(500);

            // FK-only ownership: no navigation on either side (see the query filter below).
            customer.HasOne<WorkspaceEntity>()
                .WithMany()
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Restrict);

            customer.HasQueryFilter(x => x.WorkspaceId == _currentWorkspace.WorkspaceId);
        });

        modelBuilder.Entity<ProductEntity>(product =>
        {
            product.ToTable("Products");
            product.HasKey(x => x.Id);
            product.Property(x => x.Id)
                .ValueGeneratedOnAdd();
            product.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(300);
            product.Property(x => x.Price)
                .HasPrecision(18, 2)
                .IsRequired();
            product.Property(x => x.Status)
                .HasConversion<string>()
                .HasMaxLength(50)
                .IsRequired();

            product.HasOne<WorkspaceEntity>()
                .WithMany()
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Restrict);

            product.HasQueryFilter(x => x.WorkspaceId == _currentWorkspace.WorkspaceId);
        });

        modelBuilder.Entity<ProductOrderEntity>(productOrder =>
        {
            productOrder.ToTable("ProductOrders");
            productOrder.HasKey(x => x.Id);
            productOrder.Property(x => x.Id)
                .ValueGeneratedOnAdd();
            productOrder.Property(x => x.Quantity)
                .IsRequired();
            productOrder.Property(x => x.PriceAtOrderCreation)
                .HasPrecision(18, 2)
                .IsRequired();
            productOrder.Property(x => x.DeliveryDate)
                .IsRequired();

            productOrder.HasOne(x => x.Order)
                .WithMany(x => x.Products)
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            productOrder.HasOne(x => x.Product)
                .WithMany()
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            // Ownership is inherited from the parent order rather than stored again. Without a
            // matching filter this join table is untenanted: querying it directly would return
            // every workspace's lines, and rows whose required Order is filtered out are unreachable.
            productOrder.HasQueryFilter(x => x.Order.WorkspaceId == _currentWorkspace.WorkspaceId);
        });

        modelBuilder.Entity<SolutionEntity>(solution =>
        {
            solution.ToTable("Solutions");
            solution.HasKey(x => x.Id);
            solution.Property(x => x.Id)
                .ValueGeneratedOnAdd();
            solution.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(300);
            solution.Property(x => x.Price)
                .HasPrecision(18, 2)
                .IsRequired();
            solution.Property(x => x.Status)
                .HasConversion<string>()
                .HasMaxLength(50)
                .IsRequired();

            solution.HasOne<WorkspaceEntity>()
                .WithMany()
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Restrict);

            solution.HasQueryFilter(x => x.WorkspaceId == _currentWorkspace.WorkspaceId);
        });

        modelBuilder.Entity<SolutionOrderEntity>(solutionOrder =>
        {
            solutionOrder.ToTable("SolutionOrders");
            solutionOrder.HasKey(x => x.Id);
            solutionOrder.Property(x => x.Id)
                .ValueGeneratedOnAdd();
            solutionOrder.Property(x => x.PriceAtOrderCreation)
                .HasPrecision(18, 2)
                .IsRequired();
            solutionOrder.Property(x => x.DeliveryDate)
                .IsRequired();

            solutionOrder.HasOne(x => x.Order)
                .WithMany(x => x.Solutions)
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            solutionOrder.HasOne(x => x.Solution)
                .WithMany()
                .HasForeignKey(x => x.SolutionId)
                .OnDelete(DeleteBehavior.Restrict);

            // Matches the parent order's filter (see ProductOrders above).
            solutionOrder.HasQueryFilter(x => x.Order.WorkspaceId == _currentWorkspace.WorkspaceId);
        });

        modelBuilder.Entity<OrderEntity>(order =>
        {
            order.ToTable("Orders");
            order.HasKey(x => x.Id);
            order.Property(x => x.Id)
                .ValueGeneratedOnAdd();
            // Number is assigned per-workspace in SaveChanges; unique *within* each workspace.
            order.HasIndex(x => new { x.WorkspaceId, x.Number })
                .IsUnique();
            order.Property(x => x.TotalPrice)
                .HasPrecision(18, 2)
                .IsRequired();
            order.Property(x => x.OrderDate)
                .IsRequired();
            order.Property(x => x.Note)
                .HasMaxLength(1000);
            order.Property(x => x.Status)
                .HasConversion<string>()
                .HasMaxLength(50)
                .IsRequired();

            order.HasOne(x => x.Customer)
                .WithMany()
                .HasForeignKey(x => x.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            order.HasOne<WorkspaceEntity>()
                .WithMany()
                .HasForeignKey(x => x.WorkspaceId)
                .OnDelete(DeleteBehavior.Restrict);

            order.HasQueryFilter(x => x.WorkspaceId == _currentWorkspace.WorkspaceId);
        });
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        StampWorkspaceOwnership();
        await EnforceRecordLimitAsync(cancellationToken);
        await AssignOrderNumbersAsync(cancellationToken);
        return await base.SaveChangesAsync(cancellationToken);
    }

    // Only the async path numbers orders and enforces the record limit.
    public override int SaveChanges() =>
        throw new NotSupportedException("Use SaveChangesAsync.");

    // The demo is public, so nobody may fill the database. Checked here so no write can skip it.
    private async Task EnforceRecordLimitAsync(CancellationToken cancellationToken)
    {
        await EnforceRecordLimitAsync(Customers, "customers", cancellationToken);
        await EnforceRecordLimitAsync(Products, "products", cancellationToken);
        await EnforceRecordLimitAsync(Solutions, "services", cancellationToken);
        await EnforceRecordLimitAsync(Orders, "orders", cancellationToken);
    }

    private async Task EnforceRecordLimitAsync<TEntity>(
        DbSet<TEntity> records, string label, CancellationToken cancellationToken)
        where TEntity : class, IWorkspaceOwnedEntity
    {
        var added = ChangeTracker.Entries<TEntity>().Count(x => x.State == EntityState.Added);
        if (added == 0)
            return;

        if (await records.CountAsync(cancellationToken) + added > MaxRecordsPerType)
            throw new ConflictException($"This demo holds up to {MaxRecordsPerType} {label}. Reset the data to start again.");
    }

    // Assign the current workspace to any newly-added owned entity that hasn't been stamped already.
    private void StampWorkspaceOwnership()
    {
        foreach (var entry in ChangeTracker.Entries<IWorkspaceOwnedEntity>())
        {
            if (entry.State == EntityState.Added && entry.Entity.WorkspaceId == Guid.Empty)
            {
                entry.Entity.WorkspaceId = _currentWorkspace.WorkspaceId;
            }
        }
    }

    // Give each new order a per-workspace sequential Number (every workspace's orders start at 1).
    private async Task AssignOrderNumbersAsync(CancellationToken cancellationToken)
    {
        foreach (var group in GetUnnumberedOrdersByWorkspace())
        {
            var next = await Orders
                .IgnoreQueryFilters()
                .Where(o => o.WorkspaceId == group.Key)
                .MaxAsync(o => (int?)o.Number, cancellationToken) ?? 0;

            foreach (var order in group)
            {
                order.Number = ++next;
            }
        }
    }

    private List<IGrouping<Guid, OrderEntity>> GetUnnumberedOrdersByWorkspace()
    {
        return ChangeTracker.Entries<OrderEntity>()
            .Where(e => e.State == EntityState.Added && e.Entity.Number == 0)
            .Select(e => e.Entity)
            .GroupBy(o => o.WorkspaceId)
            .ToList();
    }
}
