using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using StudentManagement.Data;
using StudentManagement.Models;

namespace StudentManagement.Controllers;

public class StudentsController(ApplicationDbContext db) : Controller
{
    public IActionResult Index() => View();

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var students = await db.Students
            .AsNoTracking()
            .OrderBy(student => student.StudentCode)
            .ToListAsync(cancellationToken);

        return Ok(students);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Student student, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return ValidationError();

        var codeExists = await db.Students
            .AnyAsync(item => item.StudentCode == student.StudentCode, cancellationToken);

        if (codeExists)
            return Conflict(new { message = "Mã sinh viên đã tồn tại." });

        db.Students.Add(student);
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new { message = "Thêm sinh viên thành công." });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(Student student, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
            return ValidationError();

        var existing = await db.Students.FindAsync([student.Id], cancellationToken);
        if (existing is null)
            return NotFound(new { message = "Không tìm thấy sinh viên." });

        var codeExists = await db.Students.AnyAsync(
            item => item.StudentCode == student.StudentCode && item.Id != student.Id,
            cancellationToken);

        if (codeExists)
            return Conflict(new { message = "Mã sinh viên đã được sử dụng." });

        existing.FullName = student.FullName;
        existing.StudentCode = student.StudentCode;
        existing.Email = student.Email;
        existing.PhoneNumber = student.PhoneNumber;
        existing.Major = student.Major;
        existing.DateOfBirth = student.DateOfBirth;

        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Cập nhật sinh viên thành công." });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var student = await db.Students.FindAsync([id], cancellationToken);
        if (student is null)
            return NotFound(new { message = "Không tìm thấy sinh viên." });

        db.Students.Remove(student);
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new { message = "Xóa sinh viên thành công." });
    }

    private BadRequestObjectResult ValidationError()
    {
        var errors = ModelState
            .Where(item => item.Value?.Errors.Count > 0)
            .ToDictionary(
                item => item.Key,
                item => item.Value!.Errors.Select(error =>
                    string.IsNullOrWhiteSpace(error.ErrorMessage)
                        ? "Giá trị không hợp lệ."
                        : error.ErrorMessage));

        return BadRequest(new
        {
            message = "Vui lòng kiểm tra lại thông tin.",
            errors
        });
    }
}
