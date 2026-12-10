using SaigonBite.Common;
using SaigonBite.DataAccess;
using SaigonBite.Domain;

namespace SaigonBite.Controllers
{
    public class LoginController
    {
        private readonly UserRepository userRepository;

        public LoginController(UserRepository userRepository)
        {
            this.userRepository = userRepository;
        }

        public User? SignIn(string email, string password)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrEmpty(password))
            {
                return null;
            }

            User? user = userRepository.FindByEmail(email);

            if (user == null || !PasswordHasher.Verify(password, user.PasswordHash))
            {
                return null;
            }

            if (!user.IsActive)
            {
                throw new AccessDeniedException(Lang.T("Tài khoản đã bị vô hiệu hóa.", "This account has been deactivated."));
            }

            Session.SignIn(user);

            if (user is Customer customer)
            {
                Lang.English = customer.PreferredLanguage == "en";
            }

            return user;
        }

        public void SignOut()
        {
            Session.SignOut();
        }
    }
}
