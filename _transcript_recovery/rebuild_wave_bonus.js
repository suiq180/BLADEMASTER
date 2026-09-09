const fs = require('fs');

function extractLastWrite(transcriptPath, fileName) {
  const lines = fs.readFileSync(transcriptPath, 'utf8').split(/\r?\n/);
  let last = null;
  for (let i = 0; i < lines.length; i++) {
    const line = lines[i];
    if (!line.includes(fileName) || !line.includes('"name":"Write"')) continue;
    try {
      const obj = JSON.parse(line);
      for (const item of obj.message?.content || []) {
        if (item?.name === 'Write' && (item.input?.path || '').includes(fileName)) {
          last = { line: i + 1, contents: item.input.contents };
        }
      }
    } catch {}
  }
  return last;
}

function extractPatches(transcriptPath, fileName) {
  const lines = fs.readFileSync(transcriptPath, 'utf8').split(/\r?\n/);
  const patches = [];
  for (let i = 0; i < lines.length; i++) {
    const line = lines[i];
    if (!line.includes(fileName) || !line.includes('StrReplace')) continue;
    try {
      const obj = JSON.parse(line);
      for (const item of obj.message?.content || []) {
        if (item?.name === 'StrReplace' && (item.input?.path || '').includes(fileName)) {
          patches.push({
            line: i + 1,
            old: item.input.old_string,
            new: item.input.new_string,
          });
        }
      }
    } catch {}
  }
  return patches;
}

function applyPatches(content, patches) {
  let applied = 0;
  let failed = [];
  for (const p of patches) {
    if (!content.includes(p.old)) {
      failed.push({ line: p.line, oldLen: p.old.length, preview: p.old.slice(0, 80) });
      continue;
    }
    content = content.replace(p.old, p.new);
    applied++;
  }
  return { content, applied, failed };
}

const basePath =
  'C:/Users/suiq1/.cursor/projects/e-BLADEMASTER-BLADEMASTER/agent-transcripts/6fb66bb7-97ea-40df-a525-6f71104225f7/6fb66bb7-97ea-40df-a525-6f71104225f7.jsonl';
const patchPath =
  'C:/Users/suiq1/.cursor/projects/e-BLADEMASTER-BLADEMASTER/agent-transcripts/f63170ef-e1ae-4d6f-a31c-030077ab176c/f63170ef-e1ae-4d6f-a31c-030077ab176c.jsonl';

const base = extractLastWrite(basePath, 'WaveBonusManager.cs');
if (!base) {
  console.error('No base write found');
  process.exit(1);
}
console.log('Base from line', base.line, 'chars', base.contents.length);

let content = base.contents;
const patches = extractPatches(patchPath, 'WaveBonusManager.cs');
console.log('Patches to apply:', patches.length);

const result = applyPatches(content, patches);
console.log('Applied', result.applied, 'Failed', result.failed.length);
if (result.failed.length) {
  fs.writeFileSync(
    'e:/BLADEMASTER/BLADEMASTER/_transcript_recovery/wave_bonus_failed_patches.json',
    JSON.stringify(result.failed, null, 2)
  );
  result.failed.forEach((f) => console.log('FAIL line', f.line, f.preview));
}

const out = 'e:/BLADEMASTER/BLADEMASTER/Assets/Scripts/WaveBonusManager.cs';
fs.writeFileSync(out, result.content);
console.log('Wrote', out, 'lines', result.content.split('\n').length);
