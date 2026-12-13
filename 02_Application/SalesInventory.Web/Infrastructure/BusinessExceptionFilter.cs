using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace SalesInventory.Web.Infrastructure;

/// <summary>
/// Turns business-rule and expected database errors into a friendly message and a redirect,
/// so users never see a stack trace and the transaction has already rolled back.
/// </summary>
public class BusinessExceptionFilter : IPageFilter
{
    private readonly ITempDataDictionaryFactory _tempData;
    private readonly ILogger<BusinessExceptionFilter> _log;

    public BusinessExceptionFilter(ITempDataDictionaryFactory tempData, ILogger<BusinessExceptionFilter> log)
    {
        _tempData = tempData;
        _log = log;
    }

    public void OnPageHandlerSelected(PageHandlerSelectedContext context) { }
    public void OnPageHandlerExecuting(PageHandlerExecutingContext context) { }

    public void OnPageHandlerExecuted(PageHandlerExecutedContext context)
    {
        if (context.Exception == null || context.ExceptionHandled) return;

        string? message = context.Exception switch
        {
            BusinessException b => b.Message,
            DbUpdateException { InnerException: SqlException sql } when sql.Number is 2601 or 2627 =>
                "العملية مكررة أو تتعارض مع بيانات موجودة (قيمة فريدة مستخدمة من قبل).",
            DbUpdateException { InnerException: SqlException sql } when sql.Number == 547 =>
                "البيانات لا تحقق قيود قاعدة البيانات (قيمة غير صالحة أو سجل مرتبط غير موجود).",
            DbUpdateException { InnerException: SqlException sql } when sql.Number == 1205 =>
                "تعارض مؤقت مع عملية أخرى. أعد المحاولة.",
            _ => null
        };
        if (message == null) return;

        _log.LogWarning(context.Exception, "Handled business error on {Path}", context.HttpContext.Request.Path);
        var temp = _tempData.GetTempData(context.HttpContext);
        temp["Error"] = message;
        var req = context.HttpContext.Request;
        context.Result = new RedirectResult(req.Path + req.QueryString);
        context.ExceptionHandled = true;
    }
}
