// The scheduler chrome's optional parts stay optional: an app that uses only the base chrome
// (src/BlaizioNw.Scheduler) builds against the timeline alone and pulls in none of the scheduler's
// optional assemblies (sources, export, calendar files, repeats, time zones, languages, the calendar views). Each optional
// project references the base chrome and its own scheduler assemblies only, and all of them are in the solution.
// Run from the repo root: node --test tests/js/*.test.mjs
import { test } from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync, readdirSync } from 'node:fs';
import { join, dirname, basename } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..', '..');
const refs = (project) => [...readFileSync(join(root, 'src', project, `${project}.csproj`), 'utf8').matchAll(/<ProjectReference Include="([^"]+)"/g)]
  .map((m) => basename(m[1], '.csproj'))
  .sort();

// Each project and what it may reference (besides NuGet packages).
const expected = {
  'BlaizioNw.Scheduler': ['BlaizioNw.Ui', 'Scheduling.Timeline'],
  // Scheduling.Export for the calendar's Print, reached only through SchedulerCalendarPrint.Create (UsePrint).
  // Scheduling.Sources for Split's drags between the calendar and the timeline (ExternalDrag.Connect, from Split only).
  'BlaizioNw.Scheduler.Calendar': ['BlaizioNw.Scheduler', 'Scheduling.Calendar', 'Scheduling.Export', 'Scheduling.Sources'],
  // The full event editor: the base chrome only (Repeat comes through the chrome's parts, the time zone through a hook).
  'BlaizioNw.Scheduler.EventDialog': ['BlaizioNw.Scheduler'],
  'BlaizioNw.Scheduler.Data': ['BlaizioNw.Scheduler', 'Scheduling.Export', 'Scheduling.Ics', 'Scheduling.Sources'],
  'BlaizioNw.Scheduler.Repeat': ['BlaizioNw.Scheduler', 'Scheduling.Recurrence'],
  'BlaizioNw.Scheduler.Zones': ['BlaizioNw.Scheduler', 'Scheduling.TimeZones'],
  // The assistant panel: the base chrome and the scheduler's assistant (the calendar comes in through a Func, not a reference).
  'BlaizioNw.Scheduler.Assistant': ['BlaizioNw.Scheduler', 'Scheduling.Assistant'],
  // My schedule as an app and the planner's requests inbox: the base chrome and the scheduler's My schedule (the calendar
  // file comes from the host, through BzMySchedule.CalendarFile).
  'BlaizioNw.Scheduler.MySchedule': ['BlaizioNw.Scheduler', 'Scheduling.MySchedule'],
};

for (const [project, want] of Object.entries(expected)) {
  test(`${project} references ${want.join(', ')}`, () => {
    assert.deepEqual(refs(project), [...want].sort());
  });
}

test('the base chrome names no optional scheduler namespace', () => {
  const dir = join(root, 'src', 'BlaizioNw.Scheduler');
  const optional = /\b(?:using|global using)\s+Scheduling\.(Sources|Export|Ics|Recurrence|TimeZones|Locales|Calendar|Assistant|MySchedule)\b/;
  const found = readdirSync(dir).filter((f) => f.endsWith('.cs')).filter((f) => optional.test(readFileSync(join(dir, f), 'utf8')));
  assert.deepEqual(found, []);
});

test('every scheduler chrome project is in the solution', () => {
  const sln = readFileSync(join(root, 'BlaizioNw.slnx'), 'utf8');
  for (const project of Object.keys(expected)) {
    assert.ok(sln.includes(`src/${project}/${project}.csproj`), `${project} is not in BlaizioNw.slnx`);
  }
});
