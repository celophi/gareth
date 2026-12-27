using Gareth.Application.Notices;
using Gareth.Shared;

namespace Gareth.Api.Admin;

public static class AdminNoticeEndpoints
{
    public static IEndpointRouteBuilder MapNoticeAdminEndpoints(this IEndpointRouteBuilder admin)
    {
        admin.MapGet(AdminRoutes.Notices, ListAsync).WithName("AdminListNotices");
        admin.MapPost(AdminRoutes.Notices, CreateAsync).WithName("AdminCreateNotice");
        admin.MapGet(AdminRoutes.Notices + "/{id}", GetAsync).WithName("AdminGetNotice");
        admin.MapPut(AdminRoutes.Notices + "/{id}", UpdateAsync).WithName("AdminUpdateNotice");
        admin.MapDelete(AdminRoutes.Notices + "/{id}", DeleteAsync).WithName("AdminDeleteNotice");
        admin.MapPost(AdminRoutes.Notices + "/{id}/images", UploadImageAsync).WithName("AdminUploadNoticeImage");
        return admin;
    }

    private static async Task<IResult> ListAsync(INoticeService noticeService, CancellationToken cancellationToken)
    {
        var notices = await noticeService.ListAsync(cancellationToken);

        return TypedResults.Ok(notices.Select(NoticeMapping.ToRecord).ToList());
    }

    private static async Task<IResult> GetAsync(string id, INoticeService noticeService, CancellationToken cancellationToken)
    {
        var notice = await noticeService.GetAsync(id, cancellationToken);

        return TypedResults.Ok(notice.ToRecord());
    }

    private static async Task<IResult> CreateAsync(NoticeChange change, INoticeService noticeService, CancellationToken cancellationToken)
    {
        var notice = await noticeService.CreateAsync(change.ToDraft(), cancellationToken);

        return TypedResults.Created($"/{AdminRoutes.Notices}/{notice.Id}", notice.ToRecord());
    }

    private static async Task<IResult> UpdateAsync(
        string id, NoticeChange change, INoticeService noticeService, CancellationToken cancellationToken)
    {
        var notice = await noticeService.UpdateAsync(id, change.ToDraft(), cancellationToken);

        return TypedResults.Ok(notice.ToRecord());
    }

    private static async Task<IResult> DeleteAsync(string id, INoticeService noticeService, CancellationToken cancellationToken)
    {
        await noticeService.DeleteAsync(id, cancellationToken);

        return TypedResults.NoContent();
    }

    private static async Task<IResult> UploadImageAsync(
        string id, HttpRequest request, INoticeService noticeService, CancellationToken cancellationToken)
    {
        var file = await NoticeImageFile.ReadAsync(request, cancellationToken);
        var image = await noticeService.UploadImageAsync(id, file.ContentType, file.Data, cancellationToken);

        return TypedResults.Ok(new NoticeImageUpload(image.Path));
    }
}
