#!/usr/bin/env python3
"""Compare native TRX and JUnit results for the same test run (T025).

Usage: compare-test-results.py <results.trx> <results.xml>

Reports case identity, outcome, and trait-metadata agreement. Exits 0 when
both files describe the same set of cases with the same outcomes; exits 1
otherwise. Trait metadata is expected in JUnit only (the VSTest adapter does
not write traits into TRX); the report states which file carries traits so
the gap stays visible in evidence.
"""

import sys
import xml.etree.ElementTree as ET

TRX_NS = "{http://microsoft.com/schemas/VisualStudio/TeamTest/2010}"


def trx_cases(path):
    root = ET.parse(path).getroot()
    cases = {}
    for result in root.iter(f"{TRX_NS}UnitTestResult"):
        cases[result.get("testName")] = result.get("outcome")
    traits = len(list(root.iter(f"{TRX_NS}Trait")))
    return cases, traits


def junit_cases(path):
    root = ET.parse(path).getroot()
    cases = {}
    for case in root.iter("testcase"):
        identity = f"{case.get('classname')}.{case.get('name')}"
        if case.find("failure") is not None or case.find("error") is not None:
            outcome = "Failed"
        elif case.find("skipped") is not None:
            outcome = "NotExecuted"
        else:
            outcome = "Passed"
        cases[identity] = outcome
    traits = sum(len(list(p.iter("property"))) for p in root.iter("properties"))
    return cases, traits


def main(argv):
    if len(argv) != 3:
        print(__doc__)
        return 2
    trx, trx_traits = trx_cases(argv[1])
    junit, junit_traits = junit_cases(argv[2])

    problems = []
    for identity in sorted(set(trx) | set(junit)):
        if identity not in trx:
            problems.append(f"only in JUnit: {identity}")
        elif identity not in junit:
            problems.append(f"only in TRX: {identity}")
        elif trx[identity] != junit[identity]:
            problems.append(
                f"outcome differs for {identity}: TRX={trx[identity]} JUnit={junit[identity]}"
            )

    print(f"TRX:   {len(trx)} cases, {trx_traits} trait elements")
    print(f"JUnit: {len(junit)} cases, {junit_traits} trait properties")
    if problems:
        print("MISMATCHES:")
        for problem in problems:
            print(f"  - {problem}")
        return 1
    print("Case identities and outcomes agree.")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
