# MSCC servers for macOS (Apple Silicon or Intel) — built from ../servers-linux sources.
#
#   brew install libusb portaudio pkg-config
#   make            # ms-sdr, sdrcore-recv, sdrcore-trans, mscc-init -> $(BINDIR)
#   make install    # also copies mscc.sh, factory tables and default inis
#
# Objects go to build/ here, so the Linux tree under servers-linux stays clean.
# No version bump: CLAUDE.md says versions move only when an order says so.

LINUX   := ../servers-linux
BINDIR  ?= $(HOME)/mscc
OBJROOT := build

CC      := clang
CXX     := clang++
BREW    ?= $(shell brew --prefix 2>/dev/null || echo /opt/homebrew)
PKGCFG  := PKG_CONFIG_PATH=$(BREW)/lib/pkgconfig:$(BREW)/opt/portaudio/lib/pkgconfig:$(BREW)/opt/libusb/lib/pkgconfig pkg-config

PA_CFLAGS  := $(shell $(PKGCFG) --cflags portaudio-2.0 2>/dev/null)
PA_LIBS    := $(shell $(PKGCFG) --libs   portaudio-2.0 2>/dev/null || echo -L$(BREW)/lib -lportaudio)
USB_CFLAGS := $(shell $(PKGCFG) --cflags libusb-1.0 2>/dev/null)
USB_LIBS   := $(shell $(PKGCFG) --libs   libusb-1.0 2>/dev/null || echo -L$(BREW)/lib -lusb-1.0)
# Code says #include <libusb-1.0/libusb.h>, so the plain Homebrew include dir is needed too.
BREW_INC   := -I$(BREW)/include

# Same warning set as Linux, plus clang errors that gcc only warns about, kept as warnings.
WARN    := -Wall -Wno-unused-variable -Wno-unused-but-set-variable -Wno-unused-function \
           -Wno-deprecated-declarations -Wno-error=implicit-function-declaration \
           -Wno-error=int-conversion -Wno-error=incompatible-function-pointer-types \
           -Wno-error=incompatible-pointer-types
ARCHFLAGS ?=
CBASE   := -O2 -g -std=gnu17 -D_DARWIN_C_SOURCE $(WARN) $(ARCHFLAGS)
CXXBASE := -O2 -g -std=c++17 -Wall $(ARCHFLAGS)
LDBASE  := $(ARCHFLAGS) -Wl,-rpath,$(BREW)/lib

RESAMPLER := IntegerRatio LinearResampler MultiChannelResampler PolyphaseResampler \
             PolyphaseResamplerMono PolyphaseResamplerStereo SincResampler SincResamplerStereo

# ---------------------------------------------------------------- ms-sdr
MSSDR_DIR  := $(LINUX)/ms-sdr/source
MSSDR_SRCS := platform_linux amplifier calibrate comm-port crc cw-snap freq_queue factory_seed \
              iq startup main-controller main message_queue power_calibration proficio-temperature \
              swr_wifi_meter cw_carrier usbcmd user_controls
MSSDR_OBJS := $(addprefix $(OBJROOT)/ms-sdr/,$(addsuffix .o,$(MSSDR_SRCS)))
$(OBJROOT)/ms-sdr/%.o: $(MSSDR_DIR)/%.c $(MSSDR_DIR)/version.h | $(OBJROOT)/ms-sdr
	$(CC) $(CBASE) -iquote $(MSSDR_DIR) $(BREW_INC) $(USB_CFLAGS) -c -o $@ $<
$(BINDIR)/ms-sdr: $(MSSDR_OBJS) | $(BINDIR)
	$(CC) $(LDBASE) -o $@ $^ -lpthread -lm $(USB_LIBS)

# ---------------------------------------------------------------- sdrcore-recv
RECV_DIR  := $(LINUX)/recv/sources
RECV_C    := platform_linux blanker dsputils filter flusher iq main panadapter print-utils \
             remote_phones sdrcore output-devices tonegen udp_thread wsfirgen cw_carrier_rx
RECV_OBJS := $(addprefix $(OBJROOT)/recv/,$(addsuffix .o,$(RECV_C) mscc_resampler)) \
             $(addprefix $(OBJROOT)/recv/resampler/,$(addsuffix .o,$(RESAMPLER)))
$(OBJROOT)/recv/%.o: $(RECV_DIR)/%.c | $(OBJROOT)/recv/resampler
	$(CC) $(CBASE) -DRON -iquote $(RECV_DIR) $(PA_CFLAGS) -c -o $@ $<
$(OBJROOT)/recv/%.o: $(RECV_DIR)/%.cpp | $(OBJROOT)/recv/resampler
	$(CXX) $(CXXBASE) -iquote $(RECV_DIR) -iquote $(RECV_DIR)/resampler -DRESAMPLER_OUTER_NAMESPACE=mscc $(PA_CFLAGS) -c -o $@ $<
$(BINDIR)/sdrcore-recv: $(RECV_OBJS) | $(BINDIR)
	$(CXX) $(LDBASE) -o $@ $^ $(PA_LIBS) -lpthread -lm

# ---------------------------------------------------------------- sdrcore-trans
TRANS_DIR  := $(LINUX)/trans/sources
TRANS_C    := platform_linux amplifier driver dsputils filter flusher input-devices iq main overdriven \
              print-utils sdrcoretx power udp_thread remote_mic alc cw_carrier wsfirgen
TRANS_OBJS := $(addprefix $(OBJROOT)/trans/,$(addsuffix .o,$(TRANS_C) mscc_resampler)) \
              $(addprefix $(OBJROOT)/trans/resampler/,$(addsuffix .o,$(RESAMPLER)))
$(OBJROOT)/trans/%.o: $(TRANS_DIR)/%.c | $(OBJROOT)/trans/resampler
	$(CC) $(CBASE) -DRON -iquote $(TRANS_DIR) $(PA_CFLAGS) -c -o $@ $<
$(OBJROOT)/trans/%.o: $(TRANS_DIR)/%.cpp | $(OBJROOT)/trans/resampler
	$(CXX) $(CXXBASE) -iquote $(TRANS_DIR) -iquote $(TRANS_DIR)/resampler -DRESAMPLER_OUTER_NAMESPACE=mscc $(PA_CFLAGS) -c -o $@ $<
$(BINDIR)/sdrcore-trans: $(TRANS_OBJS) | $(BINDIR)
	$(CXX) $(LDBASE) -o $@ $^ $(PA_LIBS) -lpthread -lm

# ---------------------------------------------------------------- mscc-init
INIT_DIR  := $(LINUX)/mscc-init/sources
INIT_OBJS := $(OBJROOT)/mscc-init/platform_linux.o $(OBJROOT)/mscc-init/main.o
$(OBJROOT)/mscc-init/%.o: $(INIT_DIR)/%.c | $(OBJROOT)/mscc-init
	$(CC) $(CBASE) -iquote $(INIT_DIR) $(BREW_INC) $(USB_CFLAGS) $(PA_CFLAGS) -c -o $@ $<
$(BINDIR)/mscc-init: $(INIT_OBJS) | $(BINDIR)
	$(CC) $(LDBASE) -o $@ $^ $(PA_LIBS) $(USB_LIBS) -lpthread -lm

# ----------------------------------------------------------------
TARGETS := $(BINDIR)/ms-sdr $(BINDIR)/sdrcore-recv $(BINDIR)/sdrcore-trans $(BINDIR)/mscc-init

.PHONY: all install check clean
all: check $(TARGETS)
	@echo "  built into $(BINDIR):"; ls -l $(TARGETS)
	@for t in $(TARGETS); do otool -L $$t | grep -E 'portaudio|libusb' || true; done

check:
	@command -v $(CC) >/dev/null || { echo "Install Xcode command line tools: xcode-select --install"; exit 1; }
	@test -e $(BREW)/include/portaudio.h || { echo "Missing PortAudio: brew install portaudio"; exit 1; }
	@test -e $(BREW)/include/libusb-1.0/libusb.h || { echo "Missing libusb: brew install libusb"; exit 1; }

install: all
	install -m 755 helpers/mscc-macos.sh $(BINDIR)/mscc.sh
	mkdir -p $(BINDIR)/factory $(HOME)/.local/mscc
	cp -R ../../factory/. $(BINDIR)/factory/
	@for f in $(LINUX)/init-files/*.ini; do b=$$(basename $$f); \
	  [ -e $(HOME)/.local/mscc/$$b ] || cp $$f $(HOME)/.local/mscc/$$b; done
	@echo "  installed mscc.sh, factory/ and any missing ~/.local/mscc/*.ini"

$(BINDIR) $(OBJROOT)/ms-sdr $(OBJROOT)/mscc-init $(OBJROOT)/recv/resampler $(OBJROOT)/trans/resampler:
	mkdir -p $@

clean:
	rm -rf $(OBJROOT)
