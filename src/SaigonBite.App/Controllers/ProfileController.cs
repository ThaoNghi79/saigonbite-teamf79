using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using SaigonBite.Common;
using SaigonBite.DataAccess;
using SaigonBite.Domain;

namespace SaigonBite.Controllers
{
    public class ProfileController
    {
        private const long MaxAvatarBytes = 5 * 1024 * 1024;
        private const int AvatarSize = 256;

        private readonly UserRepository userRepository;
        private readonly string avatarDirectory;

        public ProfileController(UserRepository userRepository, string avatarDirectory)
        {
            this.userRepository = userRepository;
            this.avatarDirectory = avatarDirectory;
        }

        public User GetProfile(string userId)
        {
            return CheckSession(userId);
        }

        public ProfileResult UpdateName(string userId, string name)
        {
            CheckSession(userId);
            string clean = name?.Trim() ?? string.Empty;

            if (clean.Length == 0)
            {
                return Fail(Lang.T("Họ tên không được để trống.", "Name is required."));
            }

            if (clean.Length > 100)
            {
                return Fail(Lang.T("Họ tên tối đa 100 ký tự.", "Name must be at most 100 characters."));
            }

            try
            {
                userRepository.UpdateName(userId, clean);
            }
            catch (DataAccessException)
            {
                return Fail(Lang.T("Không lưu được họ tên. Chưa có thay đổi nào.", "The name could not be saved. No changes made."));
            }

            return Ok(Lang.T("Đã cập nhật họ tên.", "Your name has been updated."));
        }

        public ProfileResult ChangePassword(string userId, string current, string next, string confirm)
        {
            User user = CheckSession(userId);
            List<string> errors = new List<string>();

            if (string.IsNullOrEmpty(current) || !PasswordHasher.Verify(current, user.PasswordHash))
            {
                errors.Add(Lang.T("Mật khẩu hiện tại không đúng.", "The current password is not correct."));
            }

            if (next == null || next.Length < 8 || !next.Any(char.IsLetter) || !next.Any(char.IsDigit))
            {
                errors.Add(Lang.T("Mật khẩu mới cần ít nhất 8 ký tự, có cả chữ và số.", "The new password needs at least 8 characters with letters and digits."));
            }
            else if (next == current)
            {
                errors.Add(Lang.T("Mật khẩu mới phải khác mật khẩu hiện tại.", "The new password must be different from the current one."));
            }

            if (next != confirm)
            {
                errors.Add(Lang.T("Xác nhận mật khẩu không khớp.", "The password confirmation does not match."));
            }

            if (errors.Count > 0)
            {
                return new ProfileResult(false, errors[0], errors);
            }

            try
            {
                userRepository.UpdatePassword(userId, PasswordHasher.Hash(next!));
            }
            catch (DataAccessException)
            {
                return Fail(Lang.T("Không đổi được mật khẩu. Chưa có thay đổi nào.", "The password could not be changed. No changes made."));
            }

            return Ok(Lang.T("Đã đổi mật khẩu.", "Your password has been changed."));
        }

        public ProfileResult ChangeAvatar(string userId, string sourceFile)
        {
            CheckSession(userId);
            string extension = Path.GetExtension(sourceFile).ToLowerInvariant();

            if (extension != ".png" && extension != ".jpg" && extension != ".jpeg")
            {
                return Fail(Lang.T("Chỉ nhận ảnh JPG hoặc PNG.", "Only JPG or PNG images are accepted."));
            }

            try
            {
                if (new FileInfo(sourceFile).Length > MaxAvatarBytes)
                {
                    return Fail(Lang.T("Ảnh vượt quá 5 MB.", "The image is larger than 5 MB."));
                }

                using Image source = Image.FromFile(sourceFile);
                using Bitmap avatar = new Bitmap(AvatarSize, AvatarSize);
                int side = Math.Min(source.Width, source.Height);
                Rectangle crop = new Rectangle((source.Width - side) / 2, (source.Height - side) / 2, side, side);

                using (Graphics g = Graphics.FromImage(avatar))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.DrawImage(source, new Rectangle(0, 0, AvatarSize, AvatarSize), crop, GraphicsUnit.Pixel);
                }

                Directory.CreateDirectory(avatarDirectory);
                avatar.Save(Path.Combine(avatarDirectory, userId + ".png"), ImageFormat.Png);
            }
            catch (Exception ex) when (ex is OutOfMemoryException || ex is ArgumentException)
            {
                return Fail(Lang.T("Tệp này không phải ảnh hợp lệ.", "This file is not a valid image."));
            }
            catch (IOException)
            {
                return Fail(Lang.T("Không lưu được ảnh đại diện.", "The profile picture could not be saved."));
            }
            catch (UnauthorizedAccessException)
            {
                return Fail(Lang.T("Không có quyền lưu ảnh đại diện.", "No permission to save the profile picture."));
            }

            return Ok(Lang.T("Đã cập nhật ảnh đại diện.", "Your profile picture has been updated."));
        }

        private User CheckSession(string userId)
        {
            if (Session.IsExpired || Session.CurrentUserId != userId)
            {
                throw new SessionExpiredException(Lang.T("Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.", "Your session has expired. Please sign in again."));
            }

            User? user = userRepository.FindById(userId);

            if (user == null || !user.IsActive)
            {
                throw new AccessDeniedException(Lang.T("Bạn không có quyền truy cập chức năng này.", "You are not allowed to access this function."));
            }

            Session.Touch();
            return user;
        }

        private static ProfileResult Ok(string message)
        {
            return new ProfileResult(true, message, new List<string>());
        }

        private static ProfileResult Fail(string message)
        {
            return new ProfileResult(false, message, new List<string> { message });
        }
    }
}
