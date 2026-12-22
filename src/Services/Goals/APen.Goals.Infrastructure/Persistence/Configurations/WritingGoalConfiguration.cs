using APen.Goals.Domain.Aggregates;
using APen.Goals.Domain.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace APen.Goals.Infrastructure.Persistence.Configurations;

internal sealed class WritingGoalConfiguration : IEntityTypeConfiguration<WritingGoal>
{
    public void Configure(EntityTypeBuilder<WritingGoal> builder)
    {
        builder.ToTable("WritingGoals", schema: "goals");

        builder.HasKey(g => g.Id);
        builder.Property(g => g.Id)
            .ValueGeneratedNever();

        builder.Property(g => g.AuthorId)
            .IsRequired();

        builder.HasIndex(g => g.AuthorId);

        builder.Property(g => g.Title)
            .HasMaxLength(200);

        // Maszyna stanów (Active, Completed, Cancelled...)
        builder.Property(g => g.Status)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        // Jednopolowe Value Objecty (WordCount - int)
        builder.Property(g => g.TargetWords)
            .HasConversion(w => w.Value, value => WordCount.Of(value))
            .HasColumnName("TargetWords")
            .IsRequired();

        builder.Property(g => g.CurrentWords)
            .HasConversion(w => w.Value, value => WordCount.Of(value))
            .HasColumnName("CurrentWords")
            .IsRequired();

        // Wielopolowy Value Object (GoalPeriod [2 kolumny w tej samej tabeli])
        builder.OwnsOne(g => g.Period, periodBuilder =>
        {
            periodBuilder.Property(p => p.StartDate)
                .HasColumnName("StartDate")
                .IsRequired();

            periodBuilder.Property(p => p.Deadline)
                .HasColumnName("Deadline")
                .IsRequired();
        });

        builder.Property(g => g.CompletedAt);

        // Kolekcja encji wewnętrznych agregatu (Owned Entities)
        builder.OwnsMany(g => g.ProgressEntries, entryBuilder =>
        {
            entryBuilder.ToTable("ProgressEntries", schema: "goals");
            entryBuilder.WithOwner().HasForeignKey("GoalId");

            entryBuilder.Property<int>("RowId").ValueGeneratedOnAdd();
            entryBuilder.HasKey("GoalId", "RowId");

            entryBuilder.Property(e => e.DeltaWords)
                .HasConversion(w => w.Value, value => WordCount.Of(value))
                .HasColumnName("DeltaWords")
                .IsRequired();

            entryBuilder.Property(e => e.RecordedAt)
                .IsRequired();
        });

        // Odczyt i zapis bezpośrednio przez prywatne pole _progressEntries
        builder.Navigation(g => g.ProgressEntries)
            .HasField("_progressEntries")
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
