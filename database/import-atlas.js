const fs = require("node:fs");
const path = require("node:path");
const os = require("node:os");
const { spawnSync } = require("node:child_process");
const { URL } = require("node:url");

const localDatabase = db;
const localConnection = new URL(localDatabase.getMongo().getURI());
if (localDatabase.getName() !== "CashierDb" || localConnection.protocol !== "mongodb:" ||
    !["127.0.0.1", "localhost"].includes(localConnection.hostname) ||
    localConnection.searchParams.get("directConnection") !== "true") {
    throw new Error("Connect directly to CashierDb on localhost before importing.");
}

const existingCollections = localDatabase.getCollectionNames();
if (existingCollections.length > 0) {
    throw new Error(`Local CashierDb already has collections: ${existingCollections.join(", ")}. Use an empty local database.`);
}

if (globalThis.posImportLive === true) {
    restoreFromAtlas();
} else {
    importExportedFiles();
}

print("CashierDb import finished.");

function importExportedFiles() {
    const names = ["catalog", "categories", "promotions", "accounts", "shifts", "orders", "app_metadata"];
    const collections = names.map(name => {
        const filename = path.join("database", "json", `CashierDb.${name}.json`);
        const contents = fs.readFileSync(filename, "utf8").replace(/^\uFEFF/, "");
        const documents = EJSON.parse(contents, { relaxed: false });
        if (!Array.isArray(documents) || documents.some(document =>
            document === null || typeof document !== "object" || !Object.hasOwn(document, "_id")
        )) {
            throw new Error(`Expected an array of documents with _id values in ${filename}.`);
        }

        return { name, documents };
    });

    for (const { name, documents } of collections) {
        try {
            if (documents.length === 0) {
                localDatabase.createCollection(name);
            } else {
                localDatabase.getCollection(name).insertMany(documents);
            }
        } catch (error) {
            throw new Error(`Import stopped at ${name}. Some records may already have been written to local CashierDb.`, { cause: error });
        }
        print(`${name}: ${documents.length} documents imported`);
    }
}

function restoreFromAtlas() {
    const config = fs.readFileSync("atlas-credentials.env", "utf8");
    const uriLine = config.split(/\r?\n/).find(line => line.trimStart().startsWith("MONGODB_URI="));
    if (!uriLine) {
        throw new Error("Set MONGODB_URI in atlas-credentials.env before importing from Atlas.");
    }

    const atlasUri = uriLine.slice(uriLine.indexOf("=") + 1).trim().replace(/^(['"])(.*)\1$/, "$2");
    if (!/^mongodb(?:\+srv)?:\/\//.test(atlasUri)) {
        throw new Error("Set MONGODB_URI in atlas-credentials.env before importing from Atlas.");
    }

    const tempDir = fs.mkdtempSync(path.join(os.tmpdir(), "pos-atlas-"));
    try {
        const configFile = path.join(tempDir, "mongodump.yml");
        const archive = path.join(tempDir, "CashierDb.archive.gz");
        fs.writeFileSync(configFile, `uri: ${JSON.stringify(atlasUri)}\n`, { mode: 0o600 });
        runMongoTool("mongodump", [`--config=${configFile}`, "--db=CashierDb", `--archive=${archive}`, "--gzip"]);
        runMongoTool("mongorestore", [
            `--uri=${localDatabase.getMongo().getURI()}`, `--archive=${archive}`,
            "--gzip", "--nsInclude=CashierDb.*", "--stopOnError"
        ]);
    } finally {
        fs.rmSync(tempDir, { recursive: true, force: true });
    }
}

function runMongoTool(name, args) {
    const windowsTool = path.join(process.env.ProgramFiles ?? "", "MongoDB", "Tools", "100", "bin", `${name}.exe`);
    const command = process.platform === "win32" && fs.existsSync(windowsTool) ? windowsTool : name;
    const result = spawnSync(command, args, { stdio: "inherit", windowsHide: true });
    if (result.error?.code === "ENOENT") {
        throw new Error(`Cannot find ${name}. Install MongoDB Database Tools or add the tools to PATH.`);
    }
    if (result.error || result.status !== 0) {
        throw new Error(`${name} failed. See its output above.`, { cause: result.error });
    }
}
