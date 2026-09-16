using Microsoft.EntityFrameworkCore;
using School_Management_System.Models;
using System;
using System.Security.Cryptography;
using System.Text;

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

            // Subject -> Teacher (optional: a subject may exist before a teacher is assigned)
            modelBuilder.Entity<Subject>()
                .HasOne(s => s.Teacher)
                .WithMany(t => t.Subjects)
                .HasForeignKey(s => s.TeacherId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.SetNull);

            // Class <-> Subject (many-to-many)
            modelBuilder.Entity<Class>()
                .HasMany(c => c.Subjects)
                .WithMany(s => s.Classes)
                .UsingEntity("ClassSubject");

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

            // Seed Users with exact matching SHA-256 Base64 Hashes
            modelBuilder.Entity<User>().HasData(
                new User
                {
                    Id = 1,
                    RoleId = 1,
                    FullName = "Alex Mercer",
                    Email = "alex.mercer@schoolmvc.edu",
                    PasswordHash = ComputeSha256Hash("Admin123!"),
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
                    PasswordHash = ComputeSha256Hash("Teacher123!"),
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
                    PasswordHash = ComputeSha256Hash("Student123!"),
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
                    PasswordHash = ComputeSha256Hash("Parent123!"),
                    Phone = "123-456-7893",
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 1, 1)
                },
                new User
                {
                    Id = 5,
                    RoleId = 2,
                    FullName = "Dr. Sarah Connor",
                    Email = "sarah.connor@schoolmvc.edu",
                    PasswordHash = ComputeSha256Hash("Teacher123!"),
                    Phone = "123-456-7894",
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 1, 1)
                },
                new User
                {
                    Id = 8,
                    RoleId = 3,
                    FullName = "Aliaa Ahmed",
                    Email = "aliaa.ahmed@schoolmvc.edu",
                    PasswordHash = ComputeSha256Hash("Student123!"),
                    Phone = "123-456-7895",
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 1, 1)
                },
                new User
                {
                    Id = 9,
                    RoleId = 3,
                    FullName = "Sama Ahmed",
                    Email = "sama.ahmed@schoolmvc.edu",
                    PasswordHash = ComputeSha256Hash("Student123!"),
                    Phone = "123-456-7896",
                    IsActive = true,
                    CreatedAt = new DateTime(2026, 1, 1)
                }
            );

            // Seed Classes
            modelBuilder.Entity<Class>().HasData(
                new Class { Id = 1, Name = "Grade 10 - A", GradeLevel = "Grade 10", Room = "Room 201" },
                new Class { Id = 2, Name = "Grade 11 - B", GradeLevel = "Grade 11", Room = "Room 305" },
                new Class { Id = 3, Name = "Grade 12 - A", GradeLevel = "Grade 12", Room = "Room 210" },
                new Class { Id = 4, Name = "Grade 9 - C", GradeLevel = "Grade 9", Room = "Room 102" }
            );

            // Seed Teachers
            modelBuilder.Entity<Teacher>().HasData(
                new Teacher { Id = 1, UserId = 2, Specialization = "Mathematics" },
                new Teacher { Id = 2, UserId = 5, Specialization = "Computer Science" }
            );

            // Seed Parent
            modelBuilder.Entity<Parent>().HasData(
                new Parent { Id = 1, UserId = 4 }
            );

            // Seed Students
            modelBuilder.Entity<Student>().HasData(
                new Student
                {
                    Id = 1,
                    UserId = 3,
                    StudentCode = "STU-2026-001",
                    DateOfBirth = new DateTime(2008, 5, 15),
                    ClassId = 1,
                    ParentId = 1
                },
                new Student
                {
                    Id = 2,
                    UserId = 8,
                    StudentCode = "STU-2026-002",
                    DateOfBirth = new DateTime(2008, 1, 10),
                    ClassId = 1
                },
                new Student
                {
                    Id = 3,
                    UserId = 9,
                    StudentCode = "STU-2026-003",
                    DateOfBirth = new DateTime(2008, 4, 12),
                    ClassId = 1
                }
            );

            // Seed Subjects (with real course codes and credits)
            modelBuilder.Entity<Subject>().HasData(
                new Subject { Id = 1, Name = "Mathematics", Code = "MATH-101", Credits = 4, Description = "Algebra, geometry and introductory calculus.", TeacherId = 1 },
                new Subject { Id = 2, Name = "Statistics", Code = "STAT-201", Credits = 3, Description = "Probability, data analysis and interpretation.", TeacherId = 1 },
                new Subject { Id = 3, Name = "Physics", Code = "PHYS-101", Credits = 4, Description = "Mechanics, thermodynamics and waves.", TeacherId = 2 },
                new Subject { Id = 4, Name = "Chemistry", Code = "CHEM-201", Credits = 4, Description = "Organic and inorganic chemistry fundamentals.", TeacherId = 2 },
                new Subject { Id = 5, Name = "English Literature", Code = "ENG-101", Credits = 3, Description = "Classic and modern literary analysis." },
                new Subject { Id = 6, Name = "Creative Writing", Code = "ENG-201", Credits = 2, Description = "Narrative technique and composition." },
                new Subject { Id = 7, Name = "History", Code = "HIS-101", Credits = 3, Description = "World history from antiquity to the modern era." },
                new Subject { Id = 8, Name = "Biology", Code = "BIO-101", Credits = 4, Description = "Cell biology, genetics and ecology." },
                new Subject { Id = 9, Name = "Geography", Code = "GEO-101", Credits = 2, Description = "Physical and human geography." }
            );

            // Seed Class <-> Subject assignments (class 1 keeps its existing Maths link)
            modelBuilder.Entity<Class>()
                .HasMany(c => c.Subjects)
                .WithMany(s => s.Classes)
                .UsingEntity("ClassSubject", j => j.HasData(
                    new { ClassesId = 1, SubjectsId = 1 },
                    new { ClassesId = 1, SubjectsId = 3 },
                    new { ClassesId = 1, SubjectsId = 5 },
                    new { ClassesId = 1, SubjectsId = 7 },
                    new { ClassesId = 2, SubjectsId = 2 },
                    new { ClassesId = 2, SubjectsId = 4 },
                    new { ClassesId = 2, SubjectsId = 5 },
                    new { ClassesId = 2, SubjectsId = 8 },
                    new { ClassesId = 3, SubjectsId = 2 },
                    new { ClassesId = 3, SubjectsId = 4 },
                    new { ClassesId = 3, SubjectsId = 6 },
                    new { ClassesId = 4, SubjectsId = 1 },
                    new { ClassesId = 4, SubjectsId = 3 },
                    new { ClassesId = 4, SubjectsId = 7 },
                    new { ClassesId = 4, SubjectsId = 8 }
                ));

            // Seed Grades (Populates GPA for Sarah with LetterGrade property included)
            modelBuilder.Entity<Grade>().HasData(
                new Grade { Id = 1, StudentId = 1, SubjectId = 1, Score = 88.5, LetterGrade = "B+" },
                new Grade { Id = 2, StudentId = 1, SubjectId = 1, Score = 91.5, LetterGrade = "A" }
            );

            // Seed Timetable entries (today-friendly schedule for the week)
            modelBuilder.Entity<Timetable>().HasData(
                new Timetable { Id = 1, ClassId = 1, SubjectId = 1, DayOfWeek = "Sunday", StartTime = new TimeSpan(8, 0, 0), EndTime = new TimeSpan(9, 30, 0), RoomNumber = "201" },
                new Timetable { Id = 2, ClassId = 1, SubjectId = 3, DayOfWeek = "Monday", StartTime = new TimeSpan(8, 0, 0), EndTime = new TimeSpan(9, 30, 0), RoomNumber = "201" },
                new Timetable { Id = 3, ClassId = 1, SubjectId = 5, DayOfWeek = "Tuesday", StartTime = new TimeSpan(10, 0, 0), EndTime = new TimeSpan(11, 30, 0), RoomNumber = "204" },
                new Timetable { Id = 4, ClassId = 1, SubjectId = 7, DayOfWeek = "Wednesday", StartTime = new TimeSpan(10, 0, 0), EndTime = new TimeSpan(11, 30, 0), RoomNumber = "207" },
                new Timetable { Id = 5, ClassId = 2, SubjectId = 2, DayOfWeek = "Monday", StartTime = new TimeSpan(12, 0, 0), EndTime = new TimeSpan(13, 30, 0), RoomNumber = "305" },
                new Timetable { Id = 6, ClassId = 2, SubjectId = 8, DayOfWeek = "Tuesday", StartTime = new TimeSpan(12, 0, 0), EndTime = new TimeSpan(13, 30, 0), RoomNumber = "Lab 2" }
            );

            // Seed Attendance Records
            modelBuilder.Entity<Attendance>().HasData(
                new Attendance { Id = 1, StudentId = 1, Date = new DateTime(2026, 9, 7), IsPresent = true },
                new Attendance { Id = 2, StudentId = 1, Date = new DateTime(2026, 9, 8), IsPresent = true },
                new Attendance { Id = 3, StudentId = 1, Date = new DateTime(2026, 9, 9), IsPresent = false },
                new Attendance { Id = 4, StudentId = 1, Date = new DateTime(2026, 9, 10), IsPresent = true },
                new Attendance { Id = 5, StudentId = 1, Date = new DateTime(2026, 9, 11), IsPresent = true }
            );
        }

        private static string ComputeSha256Hash(string rawData)
        {
            using var sha256Hash = SHA256.Create();
            byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(rawData));
            return Convert.ToBase64String(bytes);
        }
    }
}