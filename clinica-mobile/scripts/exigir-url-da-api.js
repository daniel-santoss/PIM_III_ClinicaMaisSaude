// Roda no começo de todo build do EAS (script "eas-build-pre-install" do package.json).
// Sem EXPO_PUBLIC_API_URL o app cairia em http://localhost:5045: o APK instala, mas não conecta.
// Melhor o build parar aqui, com a explicação.
const url = process.env.EXPO_PUBLIC_API_URL ?? '';
const perfil = process.env.EAS_BUILD_PROFILE;

if (perfil !== 'development' && !url.startsWith('https://')) {
  console.error(
    `Build "${perfil}" sem API: defina EXPO_PUBLIC_API_URL com o endereço https:// da API publicada, ` +
    'em "env" do perfil no eas.json. Ver "Build instalável (APK)" no README.'
  );
  process.exit(1);
}
