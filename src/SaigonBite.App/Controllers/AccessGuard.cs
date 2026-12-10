using SaigonBite.Common;
using SaigonBite.DataAccess;
using SaigonBite.Domain;

namespace SaigonBite.Controllers
{
    internal static class AccessGuard
    {
        public static User Require(UserRepository userRepository, string userId, UserRole role)
        {
            if (Session.IsExpired || Session.CurrentUserId != userId)
            {
                throw new SessionExpiredException(Lang.T("Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.", "Your session has expired. Please sign in again."));
            }

            User? user = userRepository.FindById(userId);

            if (user == null || !user.IsActive || user.Role != role)
            {
                throw new AccessDeniedException(Lang.T("Bạn không có quyền truy cập chức năng này.", "You are not allowed to access this function."));
            }

            Session.Touch();
            return user;
        }
    }
}
