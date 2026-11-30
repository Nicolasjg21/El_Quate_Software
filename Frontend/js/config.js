/** config.js: Configuración del cliente. */

window.ELCUATE_CONFIG = Object.freeze({
  API_URL: "https://localhost:7135",
  TIMEOUT_MS: 45000,
  TIMEOUT_LOGIN_MS: 90000,
  REINTENTOS_LECTURA: 2,
  AVISO_LENTO_MS: 4000,
  VERSION: "1.0.0",
  MANUAL_URL: "../docs/manual-usuario.pdf",
  SOPORTE: Object.freeze({
    responsable: "Administración de El Cuate",
    correo: "soportetecnicoelquate@gmail.com",
    telefono: "",
    horario: "Martes a domingo, de 2:00 p. m. a 3:00 a. m."
  })
});
