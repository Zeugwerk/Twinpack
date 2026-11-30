using System.Threading.Tasks;
using Twinpack.Models;

namespace Twinpack.Engineering.Packages
{
    /// <summary>
    /// Installs libraries on this machine for an automation interface that cannot do it itself (headless).
    /// Pass one to <see cref="Twinpack.Core.AutomationInterfaceHeadless(Twinpack.Configuration.Config, IPackageInstaller)"/>.
    /// Installing stays opt-in: only a caller that passes an installer gets an interface that installs.
    /// </summary>
    public interface IPackageInstaller
    {
        /// <summary>
        /// Installs the library files of <paramref name="package"/>. <paramref name="cachePath"/> is the folder
        /// the package was downloaded to, or <c>null</c> for Twinpack's default library cache.
        /// </summary>
        Task InstallPackageAsync(PackageItem package, string cachePath);
    }
}
