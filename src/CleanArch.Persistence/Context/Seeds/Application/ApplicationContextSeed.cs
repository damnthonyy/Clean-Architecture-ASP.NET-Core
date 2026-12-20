using CleanArch.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CleanArch.Persistence.Context.Seeds.Application;

public static class ApplicationContextSeed
{

    // Fixed keys and dates: HasData seed values must be deterministic or EF sees a model change on every run.
    private static readonly Guid concertGuid = new("b0f5c1a2-3d4e-4f60-8a71-92b3c4d5e601");
    private static readonly Guid musicalGuid = new("b0f5c1a2-3d4e-4f60-8a71-92b3c4d5e602");
    private static readonly Guid conferenceGuid = new("b0f5c1a2-3d4e-4f60-8a71-92b3c4d5e603");

    // When the seed events were scheduled. Fixed, so the seed never depends on the real clock:
    // the events stay valid seed data after their date has passed.
    private static readonly DateTime scheduledOn = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static void ApplicationSeed(this ModelBuilder modelBuilder)
    {
        CreateCategory(modelBuilder);
        CreateEvent(modelBuilder);
    }

    private static void CreateEvent(ModelBuilder modelBuilder)
    {
        List<Event> events = EventsList();
        modelBuilder.Entity<Event>().HasData(events);
    }

    private static void CreateCategory(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>().HasData(CategoryList());
    }

    private static List<Category> CategoryList()
    {
        return new List<Category>()
            {
                new Category() {Id=concertGuid  , Name= "Concert", Description= "Concert"},
                new Category() {Id=musicalGuid  , Name= "Musical", Description= "Musical"},
                new Category() {Id=conferenceGuid, Name= "Conference", Description= "Conference"}
            };
    }

    private static List<Event> EventsList()
    {
        return new List<Event>()
            {
                new Event("Guitar hits 2020", "Guitar music concert 2020", new DateTime(2027, 3, 15, 0, 0, 0, DateTimeKind.Utc), musicalGuid, scheduledOn) { Id = new Guid("e1a2b3c4-d5e6-4f70-8192-a3b4c5d6e701") },

                new Event("Guitar hits 2021", "Guitar music concert 2021", new DateTime(2027, 3, 15, 0, 0, 0, DateTimeKind.Utc), musicalGuid, scheduledOn) { Id = new Guid("e1a2b3c4-d5e6-4f70-8192-a3b4c5d6e702") },

                new Event("Event 2020", "The tech conference in c#", new DateTime(2027, 9, 15, 0, 0, 0, DateTimeKind.Utc), conferenceGuid, scheduledOn) { Id = new Guid("e1a2b3c4-d5e6-4f70-8192-a3b4c5d6e703") },

                new Event("Event 2021", "The tech conference in .net core", new DateTime(2027, 7, 15, 0, 0, 0, DateTimeKind.Utc), conferenceGuid, scheduledOn) { Id = new Guid("e1a2b3c4-d5e6-4f70-8192-a3b4c5d6e704") },
            };
    }

}