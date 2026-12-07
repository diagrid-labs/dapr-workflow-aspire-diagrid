/**
 * Render DemoTime slides headless and check they fit on a 960x540 slide.
 *
 * Run from the repo root:  node scripts/measure-slides.js <slide.md> [slide.md ...]
 *                           node scripts/measure-slides.js --png out/ <slide.md> ...
 *
 * It rebuilds the page DemoTime's PDF export builds — the extension's print.css and the
 * --vscode-* variables, the built-in `default` theme, .demo/slides/theme.css, the footer
 * template, mermaid and the Tailwind browser runtime — renders each slide at 960x540, and
 * reports whether every mermaid block produced an <svg> and whether the content overflows.
 *
 * It cannot tell you whether a slide reads well. Only looking at it does that.
 *
 * Needs playwright-chromium (npm install at the repo root) and network access: the export
 * page itself loads Tailwind, mermaid and marked from a CDN, exactly as DemoTime does.
 */
const fs = require('fs');
const path = require('path');
const os = require('os');
const url = require('url');

const REPO = path.resolve(__dirname, '..');
const EXT_GLOB = path.join(os.homedir(), '.vscode', 'extensions');

function findExtensionStyles() {
  const dirs = fs.existsSync(EXT_GLOB) ? fs.readdirSync(EXT_GLOB) : [];
  const match = dirs
    .filter((d) => d.startsWith('eliostruyf.vscode-demo-time-'))
    .sort()
    .pop();
  if (!match) {
    throw new Error('Demo Time extension not found under ' + EXT_GLOB);
  }
  return path.join(EXT_GLOB, match, 'assets', 'styles');
}

function splitFrontmatter(text) {
  const m = /^---\r?\n([\s\S]*?)\r?\n---\r?\n?/.exec(text);
  if (!m) return { frontmatter: {}, body: text };
  const frontmatter = {};
  for (const line of m[1].split(/\r?\n/)) {
    const kv = /^([A-Za-z][\w-]*):\s*(.*)$/.exec(line.trim());
    if (kv) frontmatter[kv[1]] = kv[2].trim();
  }
  return { frontmatter, body: text.slice(m[0].length) };
}

/** Mermaid fences become <pre class="mermaid"> before markdown runs, as DemoTime does. */
function extractMermaid(body) {
  const blocks = [];
  const rest = body.replace(/```mermaid\r?\n([\s\S]*?)```/g, (_, code) => {
    blocks.push(code);
    return `\n<pre class="mermaid">${blocks.length - 1}</pre>\n`;
  });
  return { body: rest, blocks };
}

function buildPage({ styles, theme, custom, footer, slides }) {
  return `<!DOCTYPE html>
<html lang="en"><head><meta charset="UTF-8">
<script src="https://cdn.jsdelivr.net/npm/@tailwindcss/browser@4"></script>
<script src="https://cdn.jsdelivr.net/npm/marked@12/marked.min.js"></script>
<style type="text/tailwindcss">
${styles}
</style>
</head>
<body data-demotime-static>
${slides
  .map(
    (s, i) => `
<div class="w-full h-full flex items-center justify-center" id="slide-${i + 1}">
  <div class="slide ${s.theme}" data-theme="${s.theme}" data-layout="${s.layout}">
    <div class="slide__container"><div class="slide__layout ${s.layout}">
      <div class="slide__content"><div class="slide__content__inner" data-md="${i}"></div></div>
      <footer class="slide__footer">${footer}</footer>
    </div></div>
  </div>
</div>`
  )
  .join('\n')}
<style type="text/tailwindcss">${slides.map((_, i) => `#slide-${i + 1}`).join(', ')} { ${theme} }</style>
<style type="text/tailwindcss">${custom}</style>
<script type="module">
  import mermaid from 'https://cdn.jsdelivr.net/npm/mermaid@11/dist/mermaid.esm.min.mjs';
  const payload = ${JSON.stringify(slides.map((s) => ({ md: s.markdown, blocks: s.blocks })))};
  document.querySelectorAll('[data-md]').forEach((el) => {
    const slide = payload[Number(el.dataset.md)];
    el.innerHTML = marked.parse(slide.md);
    el.querySelectorAll('pre.mermaid').forEach((pre) => {
      pre.textContent = slide.blocks[Number(pre.textContent)];
    });
  });
  await mermaid.initialize({ startOnLoad: false, theme: 'dark' });
  await mermaid.run({ querySelector: 'pre.mermaid' });
  window.__slidesReady = true;
</script>
</body></html>`;
}

(async () => {
  const argv = process.argv.slice(2);
  let pngDir = null;
  if (argv[0] === '--png') {
    pngDir = argv[1];
    argv.splice(0, 2);
    fs.mkdirSync(pngDir, { recursive: true });
  }
  const files = argv;
  if (files.length === 0) {
    console.error('usage: node scripts/measure-slides.js [--png DIR] <slide.md> [slide.md ...]');
    process.exit(2);
  }

  const stylesDir = findExtensionStyles();
  const printCss = fs.readFileSync(path.join(stylesDir, 'print.css'), 'utf8');
  const themeCss = fs.readFileSync(path.join(stylesDir, 'themes', 'default.css'), 'utf8');
  const customCss = fs.readFileSync(path.join(REPO, '.demo/slides/theme.css'), 'utf8');
  const footerHtml = fs.readFileSync(path.join(REPO, '.demo/templates/footer.html'), 'utf8');

  // The --vscode-* values DemoTime copies from the active colour theme. Left deliberately
  // sparse: a theme that defines no editor.foreground is the case that exposed the
  // custom-theme override bug (estruyf/vscode-demo-time#470).
  const vars = `@reference "tailwindcss";\n\n:root {\n  --vscode-editor-font-size: 14px;\n  --vscode-editor-background: #262335;\n}\n`;

  const slides = files.map((file) => {
    const raw = fs.readFileSync(path.join(REPO, file), 'utf8');
    const { frontmatter, body } = splitFrontmatter(raw);
    const { body: markdown, blocks } = extractMermaid(body);
    return {
      file,
      theme: (frontmatter.theme || 'default').toLowerCase(),
      layout: (frontmatter.layout || 'default').toLowerCase(),
      markdown,
      blocks,
    };
  });

  const html = buildPage({
    styles: vars + printCss,
    theme: themeCss,
    custom: customCss,
    footer: footerHtml,
    slides,
  });
  const tmp = path.join(REPO, `.measure-slides-${process.pid}.html`);
  fs.writeFileSync(tmp, html);

  const pw = require(path.join(REPO, 'node_modules', 'playwright-chromium'));
  const browser = await pw.chromium.launch();
  const page = await (await browser.newContext({ viewport: { width: 960, height: 540 } })).newPage();
  const problems = [];
  page.on('pageerror', (e) => problems.push('page error: ' + e.message));

  await page.goto(url.pathToFileURL(tmp).href, { waitUntil: 'networkidle' });
  await page.waitForFunction(() => window.__slidesReady === true, null, { timeout: 30000 });
  await page.emulateMedia({ media: 'print' });
  await page.waitForTimeout(1000);

  const results = await page.evaluate((count) => {
    const out = [];
    for (let i = 1; i <= count; i++) {
      const root = document.querySelector('#slide-' + i);
      const content = root.querySelector('.slide__content');
      const inner = root.querySelector('.slide__content__inner');
      const diagrams = [...inner.querySelectorAll('pre.mermaid')];
      out.push({
        expectedDiagrams: diagrams.length,
        renderedDiagrams: diagrams.filter((d) => d.querySelector('svg')).length,
        contentHeight: inner.scrollHeight,
        contentWidth: inner.scrollWidth,
        boxHeight: content.clientHeight,
        boxWidth: content.clientWidth,
        edges: [...root.querySelectorAll('svg path.flowchart-link')].map((p) => {
          // a solid mermaid link computes to '0px', not 'none'
          return parseFloat(getComputedStyle(p).strokeDasharray) > 0 ? 'dotted' : 'solid';
        }),
        diagramScale: [...inner.querySelectorAll('pre.mermaid svg')].map((svg) => {
          const intrinsic = parseFloat(getComputedStyle(svg).maxWidth) || svg.getBoundingClientRect().width;
          const avail = svg.parentElement.clientWidth;
          return { intrinsic: Math.round(intrinsic), avail: Math.round(avail) };
        }),
      });
    }
    return out;
  }, slides.length);

  let failed = false;
  results.forEach((r, i) => {
    const slide = slides[i];
    const fits = r.contentHeight <= r.boxHeight + 1 && r.contentWidth <= r.boxWidth + 1;
    const scaled = r.diagramScale.filter((d) => d.intrinsic > d.avail + 1);
    const drawn = r.renderedDiagrams === r.expectedDiagrams;
    if (!fits || !drawn || scaled.length > 0) failed = true;
    console.log(
      `${drawn && fits ? 'ok  ' : 'FAIL'} ${slide.file}\n` +
        `       diagrams ${r.renderedDiagrams}/${r.expectedDiagrams} rendered, ` +
        `edges ${r.edges.filter((e) => e === 'solid').length} solid / ` +
        `${r.edges.filter((e) => e === 'dotted').length} dotted\n` +
        `       content ${r.contentWidth}x${r.contentHeight} in box ${r.boxWidth}x${r.boxHeight}` +
        `${fits ? '' : '  <-- OVERFLOWS'}` +
        scaled
          .map(
            (d) =>
              `
       <-- DIAGRAM TOO WIDE: ${d.intrinsic}px squeezed into ${d.avail}px, ` +
              `labels render at ${Math.round((d.avail / d.intrinsic) * 100)}% size`
          )
          .join('')
    );
  });

  for (const p of problems) {
    console.log('note: ' + p);
  }

  if (pngDir) {
    for (let i = 0; i < slides.length; i++) {
      const name = path.basename(slides[i].file, '.md') + '.png';
      await page.locator('#slide-' + (i + 1)).screenshot({ path: path.join(pngDir, name) });
      console.log('       wrote ' + path.join(pngDir, name));
    }
  }

  await browser.close();
  fs.unlinkSync(tmp);
  process.exit(failed ? 1 : 0);
})().catch((e) => {
  console.error(e);
  process.exit(2);
});
