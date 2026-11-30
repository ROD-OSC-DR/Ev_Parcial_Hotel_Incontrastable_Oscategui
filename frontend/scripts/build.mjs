import { cp, mkdir, rm, writeFile } from "node:fs/promises";
import { fileURLToPath } from "node:url";
import path from "node:path";

const frontendDirectory = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");
const outputDirectory = path.join(frontendDirectory, "dist");
const apiBaseUrl = process.env.API_BASE_URL?.trim() || undefined;
const supabaseUrl = process.env.SUPABASE_URL?.trim() || "";
const supabasePublishableKey = process.env.SUPABASE_PUBLISHABLE_KEY?.trim() || "";
const isVercelBuild = process.env.VERCEL === "1";

if (isVercelBuild && !apiBaseUrl) {
  throw new Error("La variable API_BASE_URL debe configurarse en el proyecto de Vercel.");
}

if (isVercelBuild && apiBaseUrl === "same-origin") {
  throw new Error("En Vercel, API_BASE_URL debe apuntar a la API HTTPS desplegada en Render.");
}

if (isVercelBuild) {
  let parsedApiBaseUrl;
  try {
    parsedApiBaseUrl = new URL(apiBaseUrl);
  } catch {
    throw new Error("API_BASE_URL debe ser una URL absoluta válida.");
  }

  if (parsedApiBaseUrl.protocol !== "https:") {
    throw new Error("API_BASE_URL debe utilizar HTTPS en Vercel.");
  }

  if (parsedApiBaseUrl.pathname !== "/" ||
      parsedApiBaseUrl.search ||
      parsedApiBaseUrl.hash ||
      parsedApiBaseUrl.username ||
      parsedApiBaseUrl.password) {
    throw new Error("API_BASE_URL debe ser el origen HTTPS de la API, sin rutas ni credenciales.");
  }

  if (!supabaseUrl || !supabasePublishableKey) {
    throw new Error("SUPABASE_URL y SUPABASE_PUBLISHABLE_KEY deben configurarse en Vercel.");
  }

  let parsedSupabaseUrl;
  try {
    parsedSupabaseUrl = new URL(supabaseUrl);
  } catch {
    throw new Error("SUPABASE_URL debe ser una URL absoluta válida.");
  }

  if (parsedSupabaseUrl.protocol !== "https:" ||
      parsedSupabaseUrl.pathname !== "/" ||
      parsedSupabaseUrl.search ||
      parsedSupabaseUrl.hash ||
      parsedSupabaseUrl.username ||
      parsedSupabaseUrl.password) {
    throw new Error("SUPABASE_URL debe ser el Project URL HTTPS, sin rutas ni credenciales.");
  }
}

const resolvedApiBaseUrl = apiBaseUrl === "same-origin" ? "" : apiBaseUrl ?? "http://localhost:5050";

await rm(outputDirectory, { recursive: true, force: true });
await mkdir(outputDirectory, { recursive: true });
for (const page of ["index.html", "habitaciones.html", "servicios.html", "promociones.html", "admin.html"]) {
  await cp(path.join(frontendDirectory, page), path.join(outputDirectory, page));
}
await cp(path.join(frontendDirectory, "styles.css"), path.join(outputDirectory, "styles.css"));
await cp(path.join(frontendDirectory, "app.js"), path.join(outputDirectory, "app.js"));
await cp(path.join(frontendDirectory, "admin.js"), path.join(outputDirectory, "admin.js"));
await cp(path.join(frontendDirectory, "pwa.js"), path.join(outputDirectory, "pwa.js"));
await cp(path.join(frontendDirectory, "service-worker.js"), path.join(outputDirectory, "service-worker.js"));
await cp(path.join(frontendDirectory, "manifest.webmanifest"), path.join(outputDirectory, "manifest.webmanifest"));
await cp(path.join(frontendDirectory, "assets"), path.join(outputDirectory, "assets"), { recursive: true });
await writeFile(
  path.join(outputDirectory, "config.js"),
  `window.HOTEL_CONFIG = ${JSON.stringify({
    apiBaseUrl: resolvedApiBaseUrl,
    supabaseUrl,
    supabasePublishableKey
  })};\n`,
  "utf8"
);

console.log(`Frontend generado en ${outputDirectory}; API: ${resolvedApiBaseUrl || "mismo origen"}`);
