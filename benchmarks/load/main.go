// Command load keeps a fixed number of requests in flight and checks every response against the
// expected JSON. A mismatch stops the run.
//
// Adapted from Morph's load generator, Copyright (c) 2026 Edoardo Ranghieri, MIT license
// (see ../LICENSE-morph).
package main

import (
	"bytes"
	"encoding/json"
	"flag"
	"fmt"
	"io"
	"log"
	"net/http"
	"os"
	"slices"
	"strings"
	"sync"
	"time"
)

type request struct {
	url  string
	body string // The arguments of a Server Action. Empty for a GET of a route.
	want []byte
}

// fixtures lists the requests of a workload against a route handler or minimal API at base.
func fixtures(base, workload string) []request {
	switch workload {
	case "ping":
		return []request{{url: base + "ping", want: []byte(`{"message":"pong"}`)}}
	case "primes":
		return []request{{url: base + "primes", want: []byte(`{"count":2262}`)}}
	case "db", "serial", "parallel", "api":
		want := `{"values":[1]}`
		if workload == "serial" || workload == "parallel" {
			want = `{"values":[1,2,3]}`
		}
		return []request{{url: base + "workflow?mode=" + workload, want: []byte(want)}}
	case "lookup", "mixed":
	default:
		log.Fatalf("unknown workload %q", workload)
	}
	cases := make([]request, 1024)
	for i := range cases {
		id := 1 + (i*7919)%90000
		var want bytes.Buffer
		if workload == "lookup" {
			fmt.Fprintf(&want, `{"id":%d,"price":%d,"name":"item-%d"}`, id, id%1000, id)
		} else {
			want.WriteString(`{"items":[`)
			for n := id; n < id+64; n++ {
				if n != id {
					want.WriteByte(',')
				}
				fmt.Fprintf(&want, `{"id":%d,"name":"ITEM-%d","total":%d}`, n, n, (n%1000)*3)
			}
			want.WriteString("]}")
		}
		url := fmt.Sprintf("%sdatabase?mode=%s&id=%d", base, workload, id)
		cases[i] = request{url: url, want: want.Bytes()}
	}
	return cases
}

// actions turns the fixtures of a route into calls of a Server Action of the page at url.
func actions(url, workload string) []request {
	cases := fixtures("", workload)
	for i := range cases {
		cases[i].body = "[]"
		if workload == "mixed" {
			cases[i].body = fmt.Sprintf("[%d]", 1+(i*7919)%90000)
		}
		cases[i].url = url
	}
	return cases
}

var action string

func newClient() *http.Client {
	return &http.Client{
		Timeout:       10 * time.Second,
		Transport:     &http.Transport{MaxIdleConnsPerHost: 1, DisableCompression: true},
		CheckRedirect: func(*http.Request, []*http.Request) error { return http.ErrUseLastResponse },
	}
}

// result extracts the value an action returned from the React Server Components payload, where it
// is the row "1:". Anything else in the payload differs between builds.
func result(payload []byte) []byte {
	for line := range bytes.Lines(payload) {
		if value, found := bytes.CutPrefix(line, []byte("1:")); found {
			return value
		}
	}
	return payload
}

func (r request) check(client *http.Client) {
	method, body := http.MethodGet, io.Reader(nil)
	if action != "" {
		method, body = http.MethodPost, strings.NewReader(r.body)
	}
	req, err := http.NewRequest(method, r.url, body)
	if err != nil {
		log.Fatal(err)
	}
	if action != "" {
		req.Header.Set("Next-Action", action)
		req.Header.Set("Accept", "text/x-component")
		req.Header.Set("Content-Type", "text/plain;charset=UTF-8")
		req.Header.Set("Origin", "http://"+req.URL.Host)
	}
	res, err := client.Do(req)
	if err != nil {
		log.Fatal(err)
	}
	defer res.Body.Close()
	got, err := io.ReadAll(res.Body)
	if err != nil {
		log.Fatal(err)
	}
	if action != "" {
		got = result(got)
	}
	if res.StatusCode != 200 || !bytes.Equal(bytes.TrimSpace(got), r.want) {
		log.Fatalf("%s HTTP %d got %.180s want %.180s", r.url, res.StatusCode, got, r.want)
	}
}

type sample struct {
	Requests int     `json:"requests"`
	Seconds  float64 `json:"seconds"`
	RPS      float64 `json:"rps"`
	P50ms    float64 `json:"p50Ms"`
	P95ms    float64 `json:"p95Ms"`
	P99ms    float64 `json:"p99Ms"`
}

// measure sends, from every client, the next request as soon as the last one is answered.
func measure(cases []request, workers []*http.Client, duration time.Duration) sample {
	times := make([][]time.Duration, len(workers))
	var group sync.WaitGroup
	start := time.Now()
	for i, client := range workers {
		group.Go(func() {
			// Each client keeps its own stride, so that two do not ask for the same ID in turn.
			for j := i; time.Since(start) < duration; j += len(workers) {
				before := time.Now()
				cases[j%len(cases)].check(client)
				times[i] = append(times[i], time.Since(before))
			}
		})
	}
	group.Wait()
	elapsed := time.Since(start).Seconds()
	values := slices.Concat(times...)
	slices.Sort(values)
	percentile := func(n int) float64 { return float64(values[(len(values)*n-1)/100]) / 1e6 }
	return sample{len(values), elapsed, float64(len(values)) / elapsed, percentile(50), percentile(95), percentile(99)}
}

func main() {
	url := flag.String("url", "", "base of the routes, or the page of the action")
	workload := flag.String("workload", "", "ping, lookup, mixed, primes, db, serial, parallel or api")
	flag.StringVar(&action, "action", "", "id of the Server Action to call")
	clients := flag.Int("clients", 100, "requests in flight")
	warmup := flag.Int("warmup", 10, "warm-up seconds")
	seconds := flag.Int("seconds", 15, "measured seconds")
	check := flag.Bool("check", false, "verify two responses without load")
	flag.Parse()
	if *clients < 1 || *warmup < 1 || *seconds < 1 {
		log.Fatal("clients, warmup and seconds must be positive")
	}

	var cases []request
	if action != "" {
		cases = actions(*url, *workload)
	} else {
		cases = fixtures(*url, *workload)
	}
	cases[0].check(newClient())
	if *check {
		cases[1%len(cases)].check(newClient())
		return
	}

	// One reusable connection per client, opened in small batches before the warm-up.
	workers := make([]*http.Client, *clients)
	var warm sync.WaitGroup
	for i := range workers {
		workers[i] = newClient()
		warm.Go(func() { cases[i%len(cases)].check(workers[i]) })
		if (i+1)%24 == 0 {
			warm.Wait()
		}
	}
	warm.Wait()
	measure(cases, workers, time.Duration(*warmup)*time.Second)

	// The runner reads the CPU time of the servers between "ready" and the go-ahead.
	fmt.Println("ready")
	if _, err := io.ReadFull(os.Stdin, make([]byte, 1)); err != nil {
		log.Fatal(err)
	}
	if err := json.NewEncoder(os.Stdout).Encode(measure(cases, workers, time.Duration(*seconds)*time.Second)); err != nil {
		log.Fatal(err)
	}
}
