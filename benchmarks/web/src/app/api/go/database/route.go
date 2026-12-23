package route

import (
	"net/http"

	"github.com/hardkoded/nextjs-dotnet-server-actions/benchmarks/web/internal/benchdb"
	"github.com/morphtools/morph"
)

type databaseInput struct {
	Mode string `query:"mode"`
	ID   string `query:"id"`
}

// The two modes have different response shapes, which Morph cannot express in one generated binding.
var handler = morph.Handler(database)

func GET(w http.ResponseWriter, r *http.Request) {
	handler.ServeHTTP(w, r)
}

func database(r *http.Request, in databaseInput) (any, error) {
	return benchdb.Query(r.Context(), in.Mode, in.ID)
}
