-- Marcação de atraso ativo do usuário (desafio 6).
-- Também é aplicada automaticamente na inicialização pela classe DatabaseInitializer.
ALTER TABLE Usuarios ADD COLUMN possui_atraso INTEGER NOT NULL DEFAULT 0;
CREATE UNIQUE INDEX IF NOT EXISTS ux_usuarios_cpf ON Usuarios(cpf);
