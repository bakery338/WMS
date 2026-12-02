
namespace WMS.Web.ViewModels.Users
{
    public class UserIndexViewModel
    {
        public string SearchTerm { get; set; } = string.Empty;

        public List<UserListItemViewModel> Users { get; set; } = new();
    }

    public class UserListItemViewModel
    {
        public string Id { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string UserName { get; set; } = string.Empty;

        public string Email { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
