# ms-sdr Linux build (Pi OS / arm64 — real Proficio USB)
#
#   make
#   # binary: $(BINDIR)/ms-sdr
#
# Needs: libusb-1.0-0-dev, build-essential
#

CC      ?= gcc
CFLAGS  ?= -O2 -g -Wall -Wextra
# -iquote so "extern.h" resolves under source/, but <pthread.h> stays system
# (plain -I source shadows system pthread with vendored Win32 pthread.h)
# gnu17: Ubuntu 26.04 gcc 15 defaults to C23, where foo() means foo(void).
CFLAGS  += -std=gnu17 -iquote source -D__linux__
LDFLAGS ?=
LIBS    := -lpthread -lm -lusb-1.0 -lutil

# Install / run directory for all MSCC Linux binaries
BINDIR  ?= $(HOME)/mscc

SRCS = \
	source/platform_linux.c \
	source/amplifier.c \
	source/calibrate.c \
	source/comm-port.c \
	source/crc.c \
	source/cw-snap.c \
	source/freq_queue.c \
	source/factory_seed.c \
	source/iq.c \
	source/startup.c \
	source/main-controller.c \
	source/main.c \
	source/message_queue.c \
	source/power_calibration.c \
	source/proficio-temperature.c \
	source/swr_wifi_meter.c \
	source/cw_carrier.c \
	source/usbcmd.c \
	source/user_controls.c

OBJS = $(SRCS:.c=.o)
TARGET = $(BINDIR)/ms-sdr
VERSION_H = source/version.h

.PHONY: all clean bump-version

# Build only. The version is NOT bumped by a build (Ron 2026-12-01): raise it once per change
# with `make bump-version` (or edit source/version.h), so every copy of the tree keeps one number.
all: $(TARGET)

# Raise VERSION_MINOR by one (by hand, once per change).
bump-version:
	@chmod +x "$(CURDIR)/bump-version.sh" 2>/dev/null || true
	@"$(CURDIR)/bump-version.sh"

$(BINDIR):
	mkdir -p $(BINDIR)

$(TARGET): $(OBJS) | $(BINDIR)
	$(CC) $(LDFLAGS) -o $@ $(OBJS) $(LIBS)

# version.h is a dep so Core version change forces recompile of includers.
source/%.o: source/%.c $(VERSION_H)
	$(CC) $(CFLAGS) -c -o $@ $<

clean:
	rm -f $(OBJS) $(TARGET)
