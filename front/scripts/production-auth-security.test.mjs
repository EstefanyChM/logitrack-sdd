import assert from 'node:assert/strict';
import { readdir, readFile } from 'node:fs/promises';
import { extname, join, relative } from 'node:path';
import test from 'node:test';
import { fileURLToPath } from 'node:url';
import ts from 'typescript';

const projectRoot = fileURLToPath(new URL('../', import.meta.url));
const browserOutputDirectory = join(projectRoot, 'dist', 'front', 'browser');
const jwtPattern = /\beyJ[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,}\.[A-Za-z0-9_-]{8,}\b/g;

test('production browser bundles exclude development-token authentication', async () => {
  const bundleFiles = await findJavaScriptFiles(browserOutputDirectory);
  assert.ok(
    bundleFiles.length > 0,
    `No production JavaScript artifacts found in ${browserOutputDirectory}.`,
  );

  const devTokenReads = [];
  const jwtFiles = [];

  for (const filePath of bundleFiles) {
    const source = await readFile(filePath, 'utf8');
    const sourceFile = ts.createSourceFile(
      filePath,
      source,
      ts.ScriptTarget.Latest,
      true,
      ts.ScriptKind.JS,
    );

    assert.equal(
      sourceFile.parseDiagnostics.length,
      0,
      `Could not parse production JavaScript artifact ${relative(projectRoot, filePath)}.`,
    );

    collectDevTokenReads(sourceFile, filePath, devTokenReads);

    if (jwtPattern.test(source)) {
      jwtFiles.push(relative(projectRoot, filePath));
    }
    jwtPattern.lastIndex = 0;
  }

  assert.deepEqual(
    devTokenReads,
    [],
    `Production JavaScript contains executable devToken reads: ${devTokenReads.join(', ')}`,
  );
  assert.deepEqual(
    jwtFiles,
    [],
    `Production JavaScript contains a JWT-shaped token in: ${jwtFiles.join(', ')}`,
  );
});

async function findJavaScriptFiles(directory) {
  const entries = await readdir(directory, { withFileTypes: true });
  const files = [];

  for (const entry of entries) {
    const entryPath = join(directory, entry.name);
    if (entry.isDirectory()) {
      files.push(...(await findJavaScriptFiles(entryPath)));
    } else if (entry.isFile() && extname(entry.name) === '.js') {
      files.push(entryPath);
    }
  }

  return files.sort();
}

function collectDevTokenReads(sourceFile, filePath, results) {
  const visit = (node) => {
    const isPropertyRead =
      ts.isPropertyAccessExpression(node) && node.name.text === 'devToken';
    const isElementRead =
      ts.isElementAccessExpression(node) &&
      node.argumentExpression !== undefined &&
      isDevTokenPropertyName(node.argumentExpression);
    const isDestructuredRead =
      ts.isBindingElement(node) &&
      (isDevTokenPropertyName(node.propertyName) ||
        (node.propertyName === undefined && isDevTokenPropertyName(node.name)));

    if (isPropertyRead || isElementRead || isDestructuredRead) {
      const line = sourceFile.getLineAndCharacterOfPosition(node.getStart(sourceFile)).line + 1;
      results.push(`${relative(projectRoot, filePath)}:${line}`);
    }

    ts.forEachChild(node, visit);
  };

  visit(sourceFile);
}

function isDevTokenPropertyName(node) {
  if (node === undefined) {
    return false;
  }

  if (ts.isIdentifier(node) || ts.isStringLiteralLike(node)) {
    return node.text === 'devToken';
  }

  return (
    ts.isComputedPropertyName(node) &&
    ts.isStringLiteralLike(node.expression) &&
    node.expression.text === 'devToken'
  );
}
