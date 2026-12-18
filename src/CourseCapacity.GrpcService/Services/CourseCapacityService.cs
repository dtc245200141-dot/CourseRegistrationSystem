
using Grpc.Core;

namespace CourseCapacity.GrpcService.Services;

public sealed class CourseCapacityService
    : CourseCapacity.CourseCapacityBase
{
    private sealed class CourseState
    {
        public int Capacity { get; }
        public HashSet<int> ReservedStudents { get; } = new();

        public CourseState(int capacity)
        {
            Capacity = capacity;
        }
    }

    private readonly object _sync = new();

    private readonly Dictionary<int, CourseState> _courses = new()
    {
        [1] = new CourseState(2),
        [2] = new CourseState(3),
        [3] = new CourseState(1)
    };

    // Kiem tra so cho con trong
    public override Task<AvailabilityResponse> GetAvailability(
        GetAvailabilityRequest request,
        ServerCallContext context)
    {
        if (request.CourseId <= 0)
        {
            throw new RpcException(
                new Status(StatusCode.InvalidArgument,
                    "CourseId khong hop le."));
        }

        lock (_sync)
        {
            if (!_courses.TryGetValue(
                request.CourseId, out var course))
            {
                return Task.FromResult(new AvailabilityResponse
                {
                    Found = false
                });
            }

            return Task.FromResult(new AvailabilityResponse
            {
                Found = true,
                Capacity = course.Capacity,
                ReservedCount = course.ReservedStudents.Count,
                AvailableSeats =
                    course.Capacity - course.ReservedStudents.Count
            });
        }
    }

    // Giu cho
    public override Task<ReserveSeatResponse> ReserveSeat(
        ReserveSeatRequest request,
        ServerCallContext context)
    {
        ValidateStudentId(request.StudentId);
        ValidateCourseId(request.CourseId);

        lock (_sync)
        {
            if (!_courses.TryGetValue(
                request.CourseId, out var course))
            {
                return Task.FromResult(new ReserveSeatResponse
                {
                    Result = CapacityResult.CourseNotFound
                });
            }

            if (course.ReservedStudents.Contains(request.StudentId))
            {
                return Task.FromResult(new ReserveSeatResponse
                {
                    Result = CapacityResult.AlreadyReserved,
                    AvailableSeats =
                        course.Capacity - course.ReservedStudents.Count
                });
            }

            if (course.ReservedStudents.Count >= course.Capacity)
            {
                return Task.FromResult(new ReserveSeatResponse
                {
                    Result = CapacityResult.CourseFull,
                    AvailableSeats = 0
                });
            }

            course.ReservedStudents.Add(request.StudentId);

            return Task.FromResult(new ReserveSeatResponse
            {
                Result = CapacityResult.Success,
                AvailableSeats =
                    course.Capacity - course.ReservedStudents.Count
            });
        }
    }

    // Tra cho
    public override Task<ReleaseSeatResponse> ReleaseSeat(
        ReleaseSeatRequest request,
        ServerCallContext context)
    {
        ValidateStudentId(request.StudentId);
        ValidateCourseId(request.CourseId);

        lock (_sync)
        {
            if (!_courses.TryGetValue(
                request.CourseId, out var course))
            {
                return Task.FromResult(new ReleaseSeatResponse
                {
                    Result = CapacityResult.CourseNotFound
                });
            }

            if (!course.ReservedStudents.Remove(request.StudentId))
            {
                return Task.FromResult(new ReleaseSeatResponse
                {
                    Result = CapacityResult.ReservationNotFound,
                    AvailableSeats =
                        course.Capacity - course.ReservedStudents.Count
                });
            }

            return Task.FromResult(new ReleaseSeatResponse
            {
                Result = CapacityResult.Success,
                AvailableSeats =
                    course.Capacity - course.ReservedStudents.Count
            });
        }
    }

    private static void ValidateStudentId(int studentId)
    {
        if (studentId <= 0)
        {
            throw new RpcException(
                new Status(StatusCode.InvalidArgument,
                    "StudentId khong hop le."));
        }
    }

    private static void ValidateCourseId(int courseId)
    {
        if (courseId <= 0)
        {
            throw new RpcException(
                new Status(StatusCode.InvalidArgument,
                    "CourseId khong hop le."));
        }
    }
}
