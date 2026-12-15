using System.Web;
using System.Web.Optimization;

namespace ECO_Rutas_Grupo_1
{
    public class BundleConfig
    {
        // Para obtener más información sobre las uniones, visite https://go.microsoft.com/fwlink/?LinkId=301862
        public static void RegisterBundles(BundleCollection bundles)
        {
            bundles.Add(new ScriptBundle("~/bundles/jquery").Include(
                        "~/Scripts/jquery-{version}.js"));

            bundles.Add(new ScriptBundle("~/bundles/jqueryval").Include(
                        "~/Scripts/jquery.validate*"));

            // Utilice la versión de desarrollo de Modernizr para desarrollar y obtener información sobre los formularios.  De esta manera estará
            // para la producción, use la herramienta de compilación disponible en https://modernizr.com para seleccionar solo las pruebas que necesite.
            bundles.Add(new ScriptBundle("~/bundles/modernizr").Include(
                        "~/Scripts/modernizr-*"));

            bundles.Add(new Bundle("~/bundles/bootstrap").Include(
                      "~/Scripts/bootstrap.js"));

            // Persona 3: cliente único de la API (token CSRF y mensajes por código HTTP).
            // Se usa Bundle y no ScriptBundle porque el minificador de WebGrease no entiende
            // async/await y en modo Release rompería el archivo (igual que con bootstrap arriba).
            bundles.Add(new Bundle("~/bundles/ecoapi").Include(
                      "~/Scripts/eco-api.js"));

            bundles.Add(new Bundle("~/bundles/guiaasistencia").Include(
                      "~/Scripts/guia-asistencia.js"));

            bundles.Add(new StyleBundle("~/Content/css").Include(
                      "~/Content/bootstrap.css",
                      "~/Content/site.css"));
        }
    }
}
