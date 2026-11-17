# Seasonal Date Boundary 1.0.0

Authored MIT server module pinned to SPT 4.0.13. For explicit January 1–December
31 ranges it normalizes the December 31 comparison date to midnight, preserving
the full final day instead of the native 23:59:00 upper bound. Other ranges keep
native behavior. It does not enable events, alter clocks or impose a year cutoff.

Build/test using [the portable builder](../../scripts/BUILDING.md). Tests invoke
the actual native method with the Harmony patch enabled and removed. Never
install the test assembly. The installer supplies the production DLL only.
