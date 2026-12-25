using EduQuest.Domain.Core.Departments;
using EduQuest.Domain.Core.Employees;
using Microsoft.EntityFrameworkCore;

namespace EduQuest.Infrastructure.Persistence.Context;

public sealed partial class EduQuestDbContext
{
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Employee> Employees => Set<Employee>();
}
