# firstpaint.mjs raw output, baseline (client-rendered site, before prerender), 2026-12-19

| site | network | route | FCP ms | LCP ms | interactive ms | KB transferred | HTML KB |
|---|---|---|---:|---:|---:|---:|---:|
| before | 4g | `/` | 5032 | 5032 | 5029 | 4397 | 1.4 |
| before | 4g | `/components/button` | 4796 | 4796 | 4843 | 4380 | 1.4 |
| before | 4g | `/scheduler` | 5080 | 5076 | 5102 | 4380 | 1.4 |
| before | fast | `/` | 708 | 708 | 720 | 4399 | 1.4 |
| before | fast | `/components/button` | 492 | 492 | 570 | 4381 | 1.4 |
| before | fast | `/scheduler` | 804 | 804 | 820 | 4403 | 1.4 |

```
  4g /: 5266, 5029, 5038, 5008, 5026
  4g /components/button: 4777, 4863, 4844, 4837, 4843
  4g /scheduler: 5113, 5084, 5078, 5102, 5112
  fast /: 713, 659, 720, 746, 751
  fast /components/button: 581, 570, 570, 590, 561
  fast /scheduler: 827, 770, 808, 820, 857
[{"profile":"4g","route":"/","fcp":5276,"lcp":5276,"interactive":5265.800000000047,"bytes":4502952,"htmlBytes":1459},{"profile":"4g","route":"/","fcp":5032,"lcp":5032,"interactive":5028.699999999953,"bytes":4502952,"htmlBytes":1459},{"profile":"4g","route":"/","fcp":5044,"lcp":5044,"interactive":5037.899999999907,"bytes":4502952,"htmlBytes":1459},{"profile":"4g","route":"/","fcp":5020,"lcp":5020,"interactive":5008,"bytes":4501799,"htmlBytes":1459},{"profile":"4g","route":"/","fcp":5000,"lcp":5000,"interactive":5026.400000000023,"bytes":4502952,"htmlBytes":1459},{"profile":"4g","route":"/components/button","fcp":4772,"lcp":4772,"interactive":4776.599999999977,"bytes":4485168,"htmlBytes":1459},{"profile":"4g","route":"/components/button","fcp":4796,"lcp":4796,"interactive":4863,"bytes":4485168,"htmlBytes":1459},{"profile":"4g","route":"/components/button","fcp":4800,"lcp":4800,"interactive":4843.5,"bytes":4485168,"htmlBytes":1459},{"profile":"4g","route":"/components/button","fcp":4760,"lcp":4760,"interactive":4836.800000000047,"bytes":4485168,"htmlBytes":1459},{"profile":"4g","route":"/components/button","fcp":4804,"lcp":4804,"interactive":4842.900000000023,"bytes":4485168,"htmlBytes":1459},{"profile":"4g","route":"/scheduler","fcp":5096,"lcp":5096,"interactive":5112.800000000047,"bytes":4485168,"htmlBytes":1459},{"profile":"4g","route":"/scheduler","fcp":5064,"lcp":5064,"interactive":5083.800000000047,"bytes":4485168,"htmlBytes":1459},{"profile":"4g","route":"/scheduler","fcp":5064,"lcp":5064,"interactive":5078.099999999977,"bytes":4485168,"htmlBytes":1459},{"profile":"4g","route":"/scheduler","fcp":5080,"lcp":null,"interactive":5102.199999999953,"bytes":4485168,"htmlBytes":1459},{"profile":"4g","route":"/scheduler","fcp":5088,"lcp":5088,"interactive":5111.70000000007,"bytes":4485168,"htmlBytes":1459},{"profile":"fast","route":"/","fcp":660,"lcp":660,"interactive":713.0999999999767,"bytes":4504303,"htmlBytes":1459},{"profile":"fast","route":"/","fcp":656,"lcp":656,"interactive":659.4000000000233,"bytes":4507432,"htmlBytes":1459},{"profile":"fast","route":"/","fcp":708,"lcp":708,"interactive":720.1000000000931,"bytes":4507432,"htmlBytes":1459},{"profile":"fast","route":"/","fcp":756,"lcp":756,"interactive":746.2999999999302,"bytes":4504303,"htmlBytes":1459},{"profile":"fast","route":"/","fcp":768,"lcp":768,"interactive":750.8999999999069,"bytes":4504303,"htmlBytes":1459},{"profile":"fast","route":"/components/button","fcp":492,"lcp":492,"interactive":581.1999999999534,"bytes":4486519,"htmlBytes":1459},{"profile":"fast","route":"/components/button","fcp":496,"lcp":496,"interactive":570,"bytes":4486519,"htmlBytes":1459},{"profile":"fast","route":"/components/button","fcp":484,"lcp":484,"interactive":569.5999999999767,"bytes":4486519,"htmlBytes":1459},{"profile":"fast","route":"/components/button","fcp":560,"lcp":560,"interactive":589.5,"bytes":4486519,"htmlBytes":1459},{"profile":"fast","route":"/components/button","fcp":476,"lcp":476,"interactive":560.6999999999534,"bytes":4486519,"htmlBytes":1459},{"profile":"fast","route":"/scheduler","fcp":808,"lcp":808,"interactive":826.6999999999534,"bytes":4508509,"htmlBytes":1459},{"profile":"fast","route":"/scheduler","fcp":748,"lcp":748,"interactive":770.0999999999767,"bytes":4508509,"htmlBytes":1459},{"profile":"fast","route":"/scheduler","fcp":788,"lcp":788,"interactive":808,"bytes":4508509,"htmlBytes":1459},{"profile":"fast","route":"/scheduler","fcp":804,"lcp":804,"interactive":820.0999999999767,"bytes":4508509,"htmlBytes":1459},{"profile":"fast","route":"/scheduler","fcp":832,"lcp":832,"interactive":856.8000000000466,"bytes":4508509,"htmlBytes":1459}]
```

site wasm raw 17375186 gzip 4148541

Second baseline run (after the "after" run):

| site | network | route | FCP ms | LCP ms | interactive ms | KB transferred | HTML KB |
|---|---|---|---:|---:|---:|---:|---:|
| before | 4g | `/` | 5068 | 5068 | 5058 | 4397 | 1.4 |
| before | 4g | `/components/button` | 4788 | 4788 | 4844 | 4380 | 1.4 |
| before | 4g | `/scheduler` | 5092 | 5100 | 5114 | 4380 | 1.4 |
| before | fast | `/` | 712 | 712 | 723 | 4401 | 1.4 |
| before | fast | `/components/button` | 468 | 468 | 537 | 4381 | 1.4 |
| before | fast | `/scheduler` | 804 | 804 | 825 | 4403 | 1.4 |
