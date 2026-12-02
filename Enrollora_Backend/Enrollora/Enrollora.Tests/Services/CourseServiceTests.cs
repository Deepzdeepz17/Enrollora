using Enrollora.Api.DTOs;
using Enrollora.Api.Models;
using Enrollora.Api.Repositories;
using Enrollora.Api.Services;
using Enrollora.Tests.TestHelpers;
using Microsoft.EntityFrameworkCore;

namespace Enrollora.Tests.Services;

public class CourseServiceTests
{
    private static CourseService CreateService(TestDatabase db)
    {
        var courseRepository = new Repository<Course>(db.Context);
        var enrollmentRepository = new Repository<Enrollment>(db.Context);

        return new CourseService(
            courseRepository,
            enrollmentRepository);
    }

    [Fact]
    public async Task GetCourses_ReturnsAllCourses()
    {
        using var db = new TestDatabase();

        db.Context.Courses.AddRange(
            new Course
            {
                CourseName = "C#",
                Duration = "3 Months",
                Fees = 5000,
                Capacity = 30
            },
            new Course
            {
                CourseName = "Angular",
                Duration = "2 Months",
                Fees = 4000,
                Capacity = 25
            });

        await db.Context.SaveChangesAsync();

        var service = CreateService(db);

        var result = await service.GetCoursesAsync(
            new CourseQuery(),
            CancellationToken.None);

        Assert.Equal(2, result.TotalRecords);
        Assert.Equal(2, result.Items.Count);
    }

    [Fact]
    public async Task SearchCourses_ReturnsMatchingCourse()
    {
        using var db = new TestDatabase();

        db.Context.Courses.AddRange(
            new Course
            {
                CourseName = "C# Programming",
                Duration = "3 Months",
                Fees = 5000,
                Capacity = 30
            },
            new Course
            {
                CourseName = "Angular",
                Duration = "2 Months",
                Fees = 4000,
                Capacity = 25
            });

        await db.Context.SaveChangesAsync();

        var service = CreateService(db);

        var result = await service.GetCoursesAsync(
            new CourseQuery { Search = "C#" },
            CancellationToken.None);

        Assert.Single(result.Items);
        Assert.Equal("C# Programming", result.Items[0].CourseName);
    }

    [Fact]
    public async Task GetById_ReturnsCourse()
    {
        using var db = new TestDatabase();

        var course = new Course
        {
            CourseName = "C#",
            Duration = "3 Months",
            Fees = 5000,
            Capacity = 30
        };

        db.Context.Courses.Add(course);
        await db.Context.SaveChangesAsync();

        var service = CreateService(db);

        var result = await service.GetByIdAsync(
            course.CourseId,
            CancellationToken.None);

        Assert.Equal("C#", result.CourseName);
        Assert.Equal(30, result.AvailableSeats);
    }

    [Fact]
    public async Task GetById_ThrowsException_WhenCourseNotFound()
    {
        using var db = new TestDatabase();

        var service = CreateService(db);

        await Assert.ThrowsAsync<KeyNotFoundException>(
            () => service.GetByIdAsync(999, CancellationToken.None));
    }

    [Fact]
    public async Task CreateCourse_AddsNewCourse()
    {
        using var db = new TestDatabase();

        var service = CreateService(db);

        var request = new SaveCourseRequest
        {
            CourseName = "  Java  ",
            Duration = "  3 Months  ",
            Fees = 6000,
            Capacity = 40,
            IsActive = true
        };

        var result = await service.CreateAsync(
            request,
            CancellationToken.None);

        Assert.Equal("Java", result.CourseName);
        Assert.Equal("3 Months", result.Duration);
        Assert.Equal(6000, result.Fees);
        Assert.Equal(1, await db.Context.Courses.CountAsync());
    }

    [Fact]
    public async Task UpdateCourse_UpdatesCourseDetails()
    {
        using var db = new TestDatabase();

        var course = new Course
        {
            CourseName = "C#",
            Duration = "2 Months",
            Fees = 4000,
            Capacity = 20
        };

        db.Context.Courses.Add(course);
        await db.Context.SaveChangesAsync();

        var service = CreateService(db);

        var request = new SaveCourseRequest
        {
            CourseName = "Advanced C#",
            Duration = "4 Months",
            Fees = 7000,
            Capacity = 30,
            IsActive = true
        };

        var result = await service.UpdateAsync(
            course.CourseId,
            request,
            CancellationToken.None);

        Assert.Equal("Advanced C#", result.CourseName);
        Assert.Equal(7000, result.Fees);
        Assert.Equal(30, result.Capacity);
    }

    [Fact]
    public async Task UpdateCourse_RejectsCapacityBelowActiveEnrollments()
    {
        using var db = new TestDatabase();

        var course = new Course
        {
            CourseName = "C#",
            Duration = "3 Months",
            Fees = 5000,
            Capacity = 30
        };

        var student = new Student
        {
            Name = "Test Student",
            Email = "test@example.com",
            PasswordHash = "test-hash",
            Department = "CSE",
            Age = 20,
            CGPA = 8.5m
        };

        db.Context.Courses.Add(course);
        db.Context.Students.Add(student);

        await db.Context.SaveChangesAsync();

        db.Context.Enrollments.Add(new Enrollment
        {
            CourseId = course.CourseId,
            StudentId = student.StudentId,
            Status = EnrollmentStatus.Active
        });

        await db.Context.SaveChangesAsync();

        var service = CreateService(db);

        var request = new SaveCourseRequest
        {
            CourseName = "C#",
            Duration = "3 Months",
            Fees = 5000,
            Capacity = 0,
            IsActive = true
        };

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.UpdateAsync(
                course.CourseId,
                request,
                CancellationToken.None));
    }

    [Fact]
    public async Task DeactivateCourse_SetsIsActiveFalse()
    {
        using var db = new TestDatabase();

        var course = new Course
        {
            CourseName = "C#",
            Duration = "3 Months",
            Fees = 5000,
            Capacity = 30,
            IsActive = true
        };

        db.Context.Courses.Add(course);
        await db.Context.SaveChangesAsync();

        var service = CreateService(db);

        await service.DeactivateAsync(
            course.CourseId,
            CancellationToken.None);

        await db.Context.Entry(course).ReloadAsync();

        Assert.False(course.IsActive);
    }
}
