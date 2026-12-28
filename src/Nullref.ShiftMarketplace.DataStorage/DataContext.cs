namespace Nullref.ShiftMarketplace.DataStorage;

public class DataContext : Nullref.EFCore.Extensions.ContextBase
{
    // EntityDebugValidator runs on every SaveChanges in Debug builds only (standards.md §5): the
    // database never stores Guid.Empty or DateTime.MinValue / an Unspecified-kind DateTime.
#if DEBUG
    private const bool ValidateData = true;
#else
    private const bool ValidateData = false;
#endif

    public DataContext(IContextStartup startup, DbContextOptions options) : base(startup, options)
    {
        ChangeTracker.LazyLoadingEnabled = false;
    }

    public virtual DbSet<AppUser> AppUser { get; protected set; } = null!;
    public virtual DbSet<Facility> Facility { get; protected set; } = null!;
    public virtual DbSet<FacilityUnit> FacilityUnit { get; protected set; } = null!;
    public virtual DbSet<FacilityUser> FacilityUser { get; protected set; } = null!;
    public virtual DbSet<Clinician> Clinician { get; protected set; } = null!;
    public virtual DbSet<ClinicianUnitExperience> ClinicianUnitExperience { get; protected set; } = null!;
    public virtual DbSet<ClinicianAvailability> ClinicianAvailability { get; protected set; } = null!;
    public virtual DbSet<ClinicianCredentialSnapshot> ClinicianCredentialSnapshot { get; protected set; } = null!;
    public virtual DbSet<FacilityClinicianBlock> FacilityClinicianBlock { get; protected set; } = null!;
    public virtual DbSet<FacilityFavorite> FacilityFavorite { get; protected set; } = null!;
    public virtual DbSet<FacilityEscalationPolicy> FacilityEscalationPolicy { get; protected set; } = null!;
    public virtual DbSet<FacilityEscalationStep> FacilityEscalationStep { get; protected set; } = null!;
    public virtual DbSet<ShiftEscalationEvent> ShiftEscalationEvent { get; protected set; } = null!;
    public virtual DbSet<FloatPoolMember> FloatPoolMember { get; protected set; } = null!;
    public virtual DbSet<PayAdvance> PayAdvance { get; protected set; } = null!;
    public virtual DbSet<PayAdvanceBooking> PayAdvanceBooking { get; protected set; } = null!;
    public virtual DbSet<ShiftSwap> ShiftSwap { get; protected set; } = null!;
    public virtual DbSet<ShiftMessage> ShiftMessage { get; protected set; } = null!;
    public virtual DbSet<CredentialDocument> CredentialDocument { get; protected set; } = null!;
    public virtual DbSet<StoredDocument> StoredDocument { get; protected set; } = null!;
    public virtual DbSet<ClinicianFavoriteFacility> ClinicianFavoriteFacility { get; protected set; } = null!;
    public virtual DbSet<RateCard> RateCard { get; protected set; } = null!;
    public virtual DbSet<Shift> Shift { get; protected set; } = null!;
    public virtual DbSet<ShiftRequest> ShiftRequest { get; protected set; } = null!;
    public virtual DbSet<Booking> Booking { get; protected set; } = null!;
    public virtual DbSet<ReliabilityEvent> ReliabilityEvent { get; protected set; } = null!;
    public virtual DbSet<ShiftRating> ShiftRating { get; protected set; } = null!;
    public virtual DbSet<NotificationLog> NotificationLog { get; protected set; } = null!;
    public virtual DbSet<TimesheetPush> TimesheetPush { get; protected set; } = null!;
    public virtual DbSet<ShiftView> ShiftView { get; protected set; } = null!;
    public virtual DbSet<FacilityCostBaseline> FacilityCostBaseline { get; protected set; } = null!;
    public virtual DbSet<FacilityBudget> FacilityBudget { get; protected set; } = null!;
    public virtual DbSet<AuditEvent> AuditEvent { get; protected set; } = null!;
    public virtual DbSet<NotificationOutbox> NotificationOutbox { get; protected set; } = null!;
    public virtual DbSet<MessageTemplate> MessageTemplate { get; protected set; } = null!;
    public virtual DbSet<ShortLink> ShortLink { get; protected set; } = null!;
    public virtual DbSet<ContactConsent> ContactConsent { get; protected set; } = null!;
    public virtual DbSet<SmsInbound> SmsInbound { get; protected set; } = null!;
    public virtual DbSet<DeviceToken> DeviceToken { get; protected set; } = null!;

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseLazyLoadingProxies(false);
        optionsBuilder.UseSnakeCaseNamingConvention();
        base.OnConfiguring(optionsBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Case- and accent-insensitive by default, so the email uniqueness index means what a user
        // assumes it means.
        modelBuilder.HasCollation(DatabaseConstantValues.CollationName, locale: "en-u-ks-primary", provider: "icu", deterministic: false);
        modelBuilder.UseCollation(DatabaseConstantValues.CollationName);

        modelBuilder.ApplyIgnoreConfigurations([System.Reflection.Assembly.GetExecutingAssembly()]);
        modelBuilder.ApplyConfigurationsFromAssembly(System.Reflection.Assembly.GetExecutingAssembly());

        base.OnModelCreating(modelBuilder);

        // ContextBase applies its own column-type conventions inside OnModelCreating, after which a
        // [Column(TypeName = ...)] on a property is ignored. Money and rate columns (decision D8) are
        // therefore re-applied here, after the base call - the one deliberate departure from "base last".
        foreach (var property in modelBuilder.Model.GetEntityTypes().SelectMany(x => x.GetProperties()))
        {
            var typeName = property.PropertyInfo?.GetCustomAttributes(typeof(ColumnAttribute), true)
                .Cast<ColumnAttribute>()
                .Select(x => x.TypeName)
                .FirstOrDefault(x => !string.IsNullOrEmpty(x));
            if (typeName is not null) property.SetColumnType(typeName);
        }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<string>().UseCollation(DatabaseConstantValues.CollationName);

        // Hours and unit counts keep numeric(18,4); money and rates override it per property with
        // [Column(TypeName = DatabaseConstantValues.MoneyColumnType)] (decision D8).
        const string NumericSetting = "numeric(18,4)";
        configurationBuilder.Properties<decimal>().HaveColumnType(NumericSetting);
        configurationBuilder.Properties<decimal?>().HaveColumnType(NumericSetting);
        configurationBuilder.Properties<double>().HaveColumnType(NumericSetting);
        configurationBuilder.Properties<double?>().HaveColumnType(NumericSetting);
        configurationBuilder.Properties<float>().HaveColumnType(NumericSetting);
        configurationBuilder.Properties<float?>().HaveColumnType(NumericSetting);

        base.ConfigureConventions(configurationBuilder);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        Validate();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        Validate();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void Validate()
    {
        // Append-only audit log: nothing may change or remove a row once written.
        if (ChangeTracker.Entries<AuditEvent>().Any(x => x.State is EntityState.Modified or EntityState.Deleted))
            throw new InvalidOperationException("audit_event is append-only");

        if (!ValidateData) return;
        var list = ChangeTracker.Entries()
            .Where(x => x.State is EntityState.Added or EntityState.Modified)
            .Select(x => x.Entity)
            .OfType<IEntity>()
            .ToList();
        Nullref.Common.EFFunctional.EntityDebugValidator.ValidateDates(list);    // no DateTime.MinValue / Unspecified kind
        Nullref.Common.EFFunctional.EntityDebugValidator.ValidateGuids(list);    // no Guid.Empty
    }

    public virtual void DeleteItem<T>(T entity)
        where T : class, IEntity
    {
        if (entity == null) return;
        Set<T>().Remove(entity);
    }
}
