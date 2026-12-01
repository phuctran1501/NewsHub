namespace NewsHub.Application.Tests.Features.Comments.Services;

using NewsHub.Application.Features.Comments.Services;
using Xunit;

public class CommentProfanityFilterTests
{
    private readonly CommentProfanityFilter _filter = new();

    [Theory]
    [InlineData("Bài viết phân tích rất sâu sắc và dễ hiểu, cảm ơn tác giả!")]
    [InlineData("Tuyển Việt Nam thi đấu cực kỳ quyết tâm ở vòng bảng.")]
    [InlineData("Tôi cần tìm hiểu thêm về chủ đề chuyển đổi số và bán dẫn.")]
    public void Check_WithCleanComment_ShouldNotFlag(string content)
    {
        var result = _filter.Check(content);

        Assert.False(result.IsFlagged);
        Assert.Null(result.Reason);
    }

    [Theory]
    [InlineData("Bài viết quá tệ, vkl luôn")]
    [InlineData("Nhắn ngay nhà cái uy tín nhận thưởng 100%")]
    [InlineData("Thật là đồ ngu không biết gì")]
    [InlineData("What the fuck is this article?")]
    public void Check_WithProfanityOrSpam_ShouldFlag(string content)
    {
        var result = _filter.Check(content);

        Assert.True(result.IsFlagged);
        Assert.False(string.IsNullOrWhiteSpace(result.Reason));
    }

    [Fact]
    public void Check_ShouldNotTriggerFalsePositiveOnSubstrings()
    {
        // "cc" là từ cấm nhưng không được khớp trong "account" hay "access"
        var result = _filter.Check("Tài khoản account access trên hệ thống rất mượt mà.");

        Assert.False(result.IsFlagged);
    }
}
