using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoPress.Storage.Migrations
{
    /// <inheritdoc />
    public partial class AddTermsOfUsePage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                insert into pages (
                    "Title", "TitleTr", "TitleEn", "TitlePt", "Slug",
                    "Content", "ContentTr", "ContentEn", "ContentPt", "Excerpt", "Status", "PublishedAt",
                    "SeoTitle", "SeoDescription", "CanonicalUrl", "NoIndex", "CreatedAt", "UpdatedAt"
                )
                values (
                    'Kullanım Şartları | Terms of Use | Termos de Uso',
                    'Kullanım Şartları',
                    'Terms of Use',
                    'Termos de Uso',
                    'terms-of-use',
                    '',
                    '<p>Eski Pano''daki içerikler kültürel arşiv, nostalji ve genel bilgilendirme amacıyla yayınlanır. İçerikleri kişisel okuma ve paylaşım amacıyla kullanabilirsiniz; ticari yeniden yayın için izin alınması gerekir.</p><p>Sitedeki metin, görsel ve bağlantılar zaman içinde güncellenebilir. İçeriklerde doğruluk için özen gösterilir, ancak arşiv niteliğindeki bilgiler değişiklik gösterebilir.</p>',
                    '<p>Content on Eski Pano is published for cultural archive, nostalgia, and general information purposes. You may use it for personal reading and sharing; commercial republication requires permission.</p><p>Texts, images, and links on the site may be updated over time. We take care to keep content accurate, but archive-style information may change.</p>',
                    '<p>O conteúdo do Eski Pano é publicado para fins de arquivo cultural, nostalgia e informação geral. Você pode usá-lo para leitura pessoal e compartilhamento; republicação comercial exige permissão.</p><p>Textos, imagens e links do site podem ser atualizados ao longo do tempo. Procuramos manter o conteúdo correto, mas informações de caráter arquivístico podem mudar.</p>',
                    'Eski Pano kullanım şartları.',
                    'Published',
                    now(),
                    'Kullanım Şartları | Terms of Use',
                    'Eski Pano kullanım şartları.',
                    'https://eskipano.com/terms-of-use/',
                    false,
                    now(),
                    now()
                )
                on conflict ("Slug") do update
                set "Title" = excluded."Title",
                    "TitleTr" = excluded."TitleTr",
                    "TitleEn" = excluded."TitleEn",
                    "TitlePt" = excluded."TitlePt",
                    "ContentTr" = excluded."ContentTr",
                    "ContentEn" = excluded."ContentEn",
                    "ContentPt" = excluded."ContentPt",
                    "Excerpt" = excluded."Excerpt",
                    "SeoTitle" = excluded."SeoTitle",
                    "SeoDescription" = excluded."SeoDescription",
                    "CanonicalUrl" = excluded."CanonicalUrl",
                    "NoIndex" = excluded."NoIndex",
                    "UpdatedAt" = now();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                delete from pages
                where "Slug" = 'terms-of-use';
                """);
        }
    }
}
