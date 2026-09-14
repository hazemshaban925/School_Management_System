using Microsoft.EntityFrameworkCore;
using School_Management_System.Models;
using System;

namespace School_Management_System.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }

        public DbSet<Student> Students { get; set; }
        public DbSet<Teacher> Teachers { get; set; }
        public DbSet<Parent> Parents { get; set; }

        public DbSet<Class> Classes { get; set; }
        public DbSet<Subject> Subjects { get; set; }

        public DbSet<Attendance> Attendances { get; set; }
        public DbSet<Grade> Grades { get; set; }

        public DbSet<Exam> Exams { get; set; }

        public DbSet<Assignment> Assignments { get; set; }
        public DbSet<AssignmentSubmission> AssignmentSubmissions { get; set; }

        public DbSet<Timetable> Timetables { get; set; }

        public DbSet<Announcement> Announcements { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // User -> Role
            modelBuilder.Entity<User>()
                .HasOne(u => u.Role)
                .WithMany(r => r.Users)
                .HasForeignKey(u => u.RoleId)
                .OnDelete(DeleteBehavior.Restrict);

            // Student -> User
            modelBuilder.Entity<Student>()
                .HasOne(s => s.User)
                .WithMany()
                .HasForeignKey(s => s.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Teacher -> User
            modelBuilder.Entity<Teacher>()
                .HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Parent -> User
            modelBuilder.Entity<Parent>()
                .HasOne(p => p.User)
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Grade -> Student
            modelBuilder.Entity<Grade>()
                .HasOne(g => g.Student)
                .WithMany(s => s.Grades)
                .HasForeignKey(g => g.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Grade -> Subject
            modelBuilder.Entity<Grade>()
                .HasOne(g => g.Subject)
                .WithMany(s => s.Grades)
                .HasForeignKey(g => g.SubjectId)
                .OnDelete(DeleteBehavior.Restrict);

            // Attendance -> Student
            modelBuilder.Entity<Attendance>()
                .HasOne(a => a.Student)
                .WithMany(s => s.Attendances)
                .HasForeignKey(a => a.StudentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Subject -> Teacher
            modelBuilder.Entity<Subject>()
                .HasOne(s => s.Teacher)
                .WithMany(t => t.Subjects)
                .HasForeignKey(s => s.TeacherId)
                .OnDelete(DeleteBehavior.Restrict);

            // -------------------------------------------------------------------
            // DATA SEEDING
            // -------------------------------------------------------------------

            // Seed Roles
            modelBuilder.Entity<Role>().HasData(
                new Role { Id = 1, Name = "Admin" },
                new Role { Id = 2, Name = "Teacher" },
                new Role { Id = 3, Name = "Student" },
                new Role { Id = 4, Name = "Parent" }
            );

            // Seed Users
            // NOTE: PasswordHash values below are SHA-256 (Base64) of the plain
            // passwords shown in the comment, matching AccountController.HashPassword.
            modelBuilder.Entity<User>().HasData(
                new User
                {
                    Id = 1,
                    RoleId = 1,
                    FullName = "Alex Mercer",
                    Email = "alex.mercer@schoolmvc.edu",
                    PasswordHash = "PrP+ZrMeO00Q+nC1ytSccRIpSvauTkdqHEBRVdRaoSE=", // Admin123!
                    Phone = "123-456-7890",
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 1, 1)
                },
                new User
                {
                    Id = 2,
                    RoleId = 2,
                    FullName = "John Doe",
                    Email = "john.doe@schoolmvc.edu",
                    PasswordHash = "NkHDqsk1SqS4rDs2d9exo1jFNaqv4WDOCCHI+JuqfwM=", // Teacher123!
                    Phone = "123-456-7891",
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 1, 1)
                },
                new User
                {
                    Id = 3,
                    RoleId = 3,
                    FullName = "Sarah Jenkins",
                    Email = "sarah.j@example.com",
                    PasswordHash = "yyQzBz7bJcp38ERdzb1+fFaBlu7xzVTacijd0ickDi4=", // Student123!
                    Phone = "123-456-7892",
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 1, 1)
                },
                new User
                {
                    Id = 4,
                    RoleId = 4,
                    FullName = "Robert Jenkins",
                    Email = "robert.j@example.com",
                    PasswordHash = "Ofa5+K4WKIIuD4iFEoyMnkHGz8l1fg7WdC86lXRzZu8=", // Parent123!
                    Phone = "123-456-7893",
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 1, 1)
                },
                // NEW TEACHER USER (Id = 5)
                new User
                {
                    Id = 5,
                    RoleId = 2,
                    FullName = "Dr. Sarah Connor",
                    Email = "sarah.connor@schoolmvc.edu",
                    PasswordHash = "NkHDqsk1SqS4rDs2d9exo1jFNaqv4WDOCCHI+JuqfwM=", // Teacher123!
                    Phone = "123-456-7894",
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 1, 1)
                }
            );

            // Seed Classes
            modelBuilder.Entity<Class>().HasData(
                new Class { Id = 1, Name = "10-A", GradeLevel = "10th Grade" }
            );

            // Seed Teachers
            modelBuilder.Entity<Teacher>().HasData(
                new Teacher { Id = 1, UserId = 2, Specialization = "Mathematics" },
                // NEW TEACHER ENTITY (Id = 2 linked to UserId = 5)
                new Teacher { Id = 2, UserId = 5, Specialization = "Computer Science" }
            );

            // Seed Student
            modelBuilder.Entity<Student>().HasData(
                new Student
                {
                    Id = 1,
                    UserId = 3,
                    StudentCode = "STU-2026-001",
                    DateOfBirth = new DateTime(2008, 5, 15),
                    ClassId = 1
                }
            );

            // Seed Parent
            modelBuilder.Entity<Parent>().HasData(
                new Parent { Id = 1, UserId = 4 }
            );

            // Seed Subject
            modelBuilder.Entity<Subject>().HasData(
                new Subject { Id = 1, Name = "Mathematics", TeacherId = 1 }
            );

            // Seed Attendance Records for Weekly Metrics
            modelBuilder.Entity<Attendance>().HasData(
                new Attendance { Id = 1, StudentId = 1, Date = new DateTime(2026, 9, 7), IsPresent = true },
                new Attendance { Id = 2, StudentId = 1, Date = new DateTime(2026, 9, 8), IsPresent = true },
                new Attendance { Id = 3, StudentId = 1, Date = new DateTime(2026, 9, 9), IsPresent = false },
                new Attendance { Id = 4, StudentId = 1, Date = new DateTime(2026, 9, 10), IsPresent = true },
                new Attendance { Id = 5, StudentId = 1, Date = new DateTime(2026, 9, 11), IsPresent = true }
            );
        }
    }
}