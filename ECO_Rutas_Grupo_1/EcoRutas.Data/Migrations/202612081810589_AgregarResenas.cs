namespace EcoRutas.Data.Migrations
{
    using System;
    using System.Data.Entity.Migrations;
    
    public partial class AgregarResenas : DbMigration
    {
        public override void Up()
        {
            CreateTable(
                "dbo.ECO_RESENA_TB",
                c => new
                    {
                        ResenaId = c.Int(nullable: false, identity: true),
                        UsuarioId = c.String(nullable: false, maxLength: 128),
                        TourId = c.Int(nullable: false),
                        Calificacion = c.Int(nullable: false),
                        Comentario = c.String(nullable: false, maxLength: 1000),
                        Fecha = c.DateTime(nullable: false),
                        Publicada = c.Boolean(nullable: false),
                    })
                .PrimaryKey(t => t.ResenaId)
                .ForeignKey("dbo.ECO_TOUR_TB", t => t.TourId)
                .ForeignKey("dbo.AspNetUsers", t => t.UsuarioId)
                .Index(t => new { t.UsuarioId, t.TourId }, unique: true);
            
        }
        
        public override void Down()
        {
            DropForeignKey("dbo.ECO_RESENA_TB", "UsuarioId", "dbo.AspNetUsers");
            DropForeignKey("dbo.ECO_RESENA_TB", "TourId", "dbo.ECO_TOUR_TB");
            DropIndex("dbo.ECO_RESENA_TB", new[] { "UsuarioId", "TourId" });
            DropTable("dbo.ECO_RESENA_TB");
        }
    }
}
